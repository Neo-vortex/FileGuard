using FileGuard.Core.Abstractions;
using FileGuard.Core.Detectors;
using FileGuard.Core.Internal;
using FileGuard.Core.Models;

namespace FileGuard.Core;

/// <summary>
/// Fluent builder for creating an <see cref="IFileTypeGuard"/> without a DI container, e.g. in a
/// console app, a background worker, or a unit test. ASP.NET Core apps should instead use
/// <c>services.AddFileGuard(...)</c> from the FileGuard.AspNetCore package.
/// </summary>
public sealed class FileGuardBuilder
{
    private readonly SignatureDetectorRegistry _registry = new();
    private readonly FileGuardOptions _options = new();
    private bool _builtInDetectorsAdded;

    /// <summary>Registers the five out-of-the-box detectors: JPEG, PNG, PDF, DOCX, XLSX.</summary>
    public FileGuardBuilder AddBuiltInDetectors()
    {
        if (_builtInDetectorsAdded)
        {
            return this;
        }

        _registry.Register(new JpegSignatureDetector());
        _registry.Register(new PngSignatureDetector());
        _registry.Register(new PdfSignatureDetector());
        _registry.Register(new DocxSignatureDetector());
        _registry.Register(new XlsxSignatureDetector());

        _builtInDetectorsAdded = true;
        return this;
    }

    /// <summary>Registers a custom or third-party detector, e.g. for GIF, WEBP, PPTX, ZIP, ...</summary>
    public FileGuardBuilder AddDetector(IFileSignatureDetector detector)
    {
        _registry.Register(detector);
        return this;
    }

    /// <summary>Registers a custom or third-party detector by type, constructed via <c>new T()</c>.</summary>
    public FileGuardBuilder AddDetector<T>() where T : IFileSignatureDetector, new()
    {
        return AddDetector(new T());
    }

    /// <summary>Mutates global FileGuard options (header read size, strictness flags, ...).</summary>
    public FileGuardBuilder ConfigureOptions(Action<FileGuardOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(_options);
        return this;
    }

    public IFileTypeGuard Build() => new FileTypeGuard(_registry, _options);
}
