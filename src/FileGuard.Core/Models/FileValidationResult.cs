namespace FileGuard.Core.Models;

/// <summary>Machine-readable reason code explaining why validation failed (or that it succeeded).</summary>
public enum FileValidationErrorCode
{
    None = 0,

    /// <summary>The file has no name/extension where one was required.</summary>
    MissingExtension,

    /// <summary>The extension is not present in the caller-supplied allow-list.</summary>
    ExtensionNotAllowed,

    /// <summary>The file was empty (zero bytes).</summary>
    EmptyFile,

    /// <summary>No registered detector recognized the file's magic bytes at all.</summary>
    UnknownSignature,

    /// <summary>The magic bytes matched a known format, but that format is not in the allow-list
    /// (e.g. a real PNG uploaded as "image.png" but PNG itself is not an allowed type).</summary>
    SignatureNotAllowed,

    /// <summary>The declared extension and the detected real signature belong to different formats
    /// (e.g. a PNG file renamed to "invoice.pdf").</summary>
    ExtensionSignatureMismatch,

    /// <summary>The header matched a container format (e.g. ZIP) but the deep structural check
    /// (e.g. required OOXML parts) failed, so the true format could not be confirmed.</summary>
    DeepValidationFailed,
}

/// <summary>Result of validating a single file.</summary>
public sealed class FileValidationResult
{
    public bool IsValid { get; init; }

    public FileValidationErrorCode ErrorCode { get; init; } = FileValidationErrorCode.None;

    /// <summary>Human readable explanation, safe to log or return to an API caller.</summary>
    public string? Message { get; init; }

    /// <summary>The extension supplied by the caller (e.g. via the file name), lower-cased, with leading dot.</summary>
    public string? DeclaredExtension { get; init; }

    /// <summary>Name of the format detected purely from file content (e.g. "PNG"), if any was recognized.</summary>
    public string? DetectedTypeName { get; init; }

    /// <summary>MIME type that corresponds to <see cref="DetectedTypeName"/>, if any.</summary>
    public string? DetectedMimeType { get; init; }

    public static FileValidationResult Success(string? declaredExtension, string detectedTypeName, string detectedMimeType) => new()
    {
        IsValid = true,
        ErrorCode = FileValidationErrorCode.None,
        Message = "File passed extension and signature validation.",
        DeclaredExtension = declaredExtension,
        DetectedTypeName = detectedTypeName,
        DetectedMimeType = detectedMimeType,
    };

    public static FileValidationResult Failure(FileValidationErrorCode code, string message, string? declaredExtension = null, string? detectedTypeName = null, string? detectedMimeType = null) => new()
    {
        IsValid = false,
        ErrorCode = code,
        Message = message,
        DeclaredExtension = declaredExtension,
        DetectedTypeName = detectedTypeName,
        DetectedMimeType = detectedMimeType,
    };
}
