# FileGuard

A small, dependency-free **file extension + magic-signature validation guard** for upload
pipelines, targeting **.NET 10**.

Two packages:

| Project | Purpose |
|---|---|
| `FileGuard.Core` | Pure BCL logic: extension allow-listing, magic-byte signature detection, deep OOXML (docx/xlsx) verification. No ASP.NET Core dependency — usable from console apps, workers, tests. |
| `FileGuard.AspNetCore` | DI integration (`AddFileGuard(...)`) + `IUploadFileGuard`, which accepts `IFormFile`, `IFormFileCollection`, `IEnumerable<IFormFile>`, `Stream`, and `byte[]`. |

Also included: `samples/FileGuard.Sample.Api` — a minimal API showing all four upload shapes, plus
an example of a **third-party-style detector** (GIF) registered alongside the built-ins.

## Why both a signature *and* an extension check?

Extensions are just metadata a user can rename at will (`malware.exe` → `invoice.pdf`). FileGuard
checks the **declared extension** against your allow-list, and **independently** inspects the file's
actual bytes:

1. Fast header/"magic number" check (first few bytes).
2. For ZIP-based Office formats (DOCX/XLSX), a **deep check** — since DOCX, XLSX, PPTX, ODT, ODS and
   EPUB all share the exact same ZIP header (`50 4B 03 04`), FileGuard opens the ZIP central
   directory and requires a format-specific part to exist (`word/document.xml` for DOCX,
   `xl/workbook.xml` for XLSX) before accepting the file.
3. Finally, the two results are cross-checked: if the extension says `.pdf` but the bytes say PNG,
   validation fails with `ExtensionSignatureMismatch`.

## Built-in signatures

| Format | Extensions | Magic bytes | Notes |
|---|---|---|---|
| JPEG | `.jpg`, `.jpeg` | `FF D8 FF` | Common 3-byte prefix shared by all JPEG variants (JFIF/EXIF/raw). |
| PNG | `.png` | `89 50 4E 47 0D 0A 1A 0A` | Full 8-byte signature. |
| PDF | `.pdf` | `25 50 44 46 2D` (`%PDF-`) | |
| DOCX | `.docx` | `50 4B 03 04` (ZIP) + deep check | Requires `word/document.xml` entry. |
| XLSX | `.xlsx` | `50 4B 03 04` (ZIP) + deep check | Requires `xl/workbook.xml` entry. |

## Quick start (ASP.NET Core)

```csharp
// Program.cs
builder.Services.AddFileGuard(); // registers JPEG/PNG/PDF/DOCX/XLSX out of the box

app.MapPost("/upload", async (IFormFile file, IUploadFileGuard guard) =>
{
    var allowed = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".docx", ".xlsx" };
    var result = await guard.ValidateAsync(file, allowed);
    return result.IsValid ? Results.Ok(result) : Results.BadRequest(result);
});
```

`IUploadFileGuard` overloads:

```csharp
Task<FileValidationResult> ValidateAsync(IFormFile file, IEnumerable<string> allowedExtensions, CancellationToken ct = default);
Task<IReadOnlyList<FileValidationResult>> ValidateAsync(IFormFileCollection files, IEnumerable<string> allowedExtensions, CancellationToken ct = default);
Task<IReadOnlyList<FileValidationResult>> ValidateAsync(IEnumerable<IFormFile> files, IEnumerable<string> allowedExtensions, CancellationToken ct = default);
Task<FileValidationResult> ValidateAsync(Stream content, string? fileName, IEnumerable<string> allowedExtensions, CancellationToken ct = default);
Task<FileValidationResult> ValidateAsync(byte[] content, IEnumerable<string> allowedExtensions, CancellationToken ct = default);
```

> **Note on `byte[]`**: there is no file name, so there's nothing to compare an extension against.
> That overload validates the payload's *content signature* only, and checks that the detected
> format maps to one of the extensions in your allow-list (e.g. passing `{".png", ".jpg"}` accepts
> raw bytes that are really a PNG or JPEG, no matter what they'd be named).

## Quick start (plain .NET, no DI)

```csharp
using FileGuard.Core;

IFileTypeGuard guard = new FileGuardBuilder()
    .AddBuiltInDetectors()
    .Build();

await using var stream = File.OpenRead("invoice.pdf");
var result = await guard.ValidateAsync(stream, "invoice.pdf", new[] { ".pdf" });

if (!result.IsValid)
{
    Console.WriteLine($"{result.ErrorCode}: {result.Message}");
}
```

## Extensibility: adding a new format

Implement `IFileSignatureDetector` (in `FileGuard.Core.Abstractions`):

```csharp
public sealed class WebpSignatureDetector : IFileSignatureDetector
{
    public string TypeName => "WEBP";
    public IReadOnlyCollection<string> Extensions { get; } = new[] { ".webp" };
    public string MimeType => "image/webp";
    public int MinHeaderBytes => 12;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        // RIFF....WEBP
        return header.Length >= 12
            && header[0..4].SequenceEqual("RIFF"u8)
            && header[8..12].SequenceEqual("WEBP"u8);
    }
}
```

Register it:

```csharp
// ASP.NET Core
builder.Services.AddFileGuard(configureDetectors: d => d.AddDetector<WebpSignatureDetector>());

// Plain .NET
var guard = new FileGuardBuilder()
    .AddBuiltInDetectors()
    .AddDetector<WebpSignatureDetector>()
    .Build();
```

For another ZIP-based Office format (e.g. PPTX), inherit `OpenXmlSignatureDetectorBase` and only
specify the required entry path:

```csharp
public sealed class PptxSignatureDetector : OpenXmlSignatureDetectorBase
{
    public override string TypeName => "PPTX";
    public override IReadOnlyCollection<string> Extensions { get; } = new[] { ".pptx" };
    public override string MimeType => "application/vnd.openxmlformats-officedocument.presentationml.presentation";
    protected override string RequiredEntryPath => "ppt/presentation.xml";
}
```

See `samples/FileGuard.Sample.Api/GifSignatureDetector.cs` for a full worked example of a
"third-party package" style detector, wired up in `Program.cs`.

## `FileValidationResult`

```csharp
public sealed class FileValidationResult
{
    public bool IsValid { get; }
    public FileValidationErrorCode ErrorCode { get; }   // None on success
    public string? Message { get; }
    public string? DeclaredExtension { get; }
    public string? DetectedTypeName { get; }             // e.g. "PNG"
    public string? DetectedMimeType { get; }              // e.g. "image/png"
}
```

`FileValidationErrorCode`: `MissingExtension`, `ExtensionNotAllowed`, `EmptyFile`,
`UnknownSignature`, `SignatureNotAllowed`, `ExtensionSignatureMismatch`, `DeepValidationFailed`.

## `FileGuardOptions`

```csharp
public sealed class FileGuardOptions
{
    public int MaxHeaderBytesToRead { get; set; } = 64;
    public bool EnforceExtensionMatchesSignature { get; set; } = true;
    public bool RejectUnknownSignatures { get; set; } = true;
}
```

## Project layout

```
FileGuard.sln
src/
  FileGuard.Core/
    Abstractions/          IFileSignatureDetector, IFileTypeGuard, ISignatureDetectorRegistry
    Models/                FileValidationResult, FileValidationErrorCode, FileGuardOptions
    Detectors/              Jpeg/Png/Pdf/Docx/Xlsx detectors + OpenXmlSignatureDetectorBase
    Internal/               SignatureDetectorRegistry, FileTypeGuard (default implementations)
    FileGuardBuilder.cs     Fluent, DI-free builder
  FileGuard.AspNetCore/
    ServiceCollectionExtensions.cs   AddFileGuard(...)
    IUploadFileGuard.cs / UploadFileGuard.cs
    IFileGuardDetectorBuilder.cs
samples/
  FileGuard.Sample.Api/    Minimal API demonstrating all 4 input shapes + a sample 3rd-party detector
```

## Build

This was authored file-by-file without invoking the `dotnet` CLI. To build once you unpack it:

```bash
dotnet restore FileGuard.sln
dotnet build FileGuard.sln
```

Requires the .NET 10 SDK.
