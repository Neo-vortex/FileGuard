namespace FileGuard.Core.Abstractions;

/// <summary>
/// Mutable registry of <see cref="IFileSignatureDetector"/> instances. This is the extensibility seam:
/// third-party packages (or your own code) call <see cref="Register"/> to add support for additional
/// file formats without touching FileGuard.Core itself.
/// </summary>
public interface ISignatureDetectorRegistry
{
    /// <summary>Registers a detector. Registering a detector for an extension that is already
    /// registered replaces the previous one, so consumers can override built-in detectors too.</summary>
    void Register(IFileSignatureDetector detector);

    /// <summary>All currently registered detectors.</summary>
    IReadOnlyCollection<IFileSignatureDetector> All { get; }

    /// <summary>Looks up every detector capable of handling the given extension (leading dot, any case).</summary>
    IReadOnlyCollection<IFileSignatureDetector> GetByExtension(string extension);
}
