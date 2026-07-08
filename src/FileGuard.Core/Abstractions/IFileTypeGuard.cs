using FileGuard.Core.Models;

namespace FileGuard.Core.Abstractions;

/// <summary>
/// The main entry point of FileGuard. Validates a file's declared extension against a caller-supplied
/// allow-list, and validates the file's real content against its magic-byte signature (and, for
/// container formats, a deeper structural check) so a renamed/spoofed file cannot slip through.
/// </summary>
public interface IFileTypeGuard
{
    /// <summary>
    /// Validates a seekable stream. When <paramref name="fileName"/> is supplied, the extension is
    /// checked against <paramref name="allowedExtensions"/> too. Pass <c>null</c> for
    /// <paramref name="fileName"/> to skip the extension check entirely (e.g. for raw byte[] payloads
    /// that carry no file name at all).
    /// </summary>
    Task<FileValidationResult> ValidateAsync(
        Stream content,
        string? fileName,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the registered detector list (built-in + externally added ones). Useful for diagnostics
    /// or for building UI hints such as "allowed types: jpg, png, pdf, docx, xlsx".
    /// </summary>
    IReadOnlyCollection<IFileSignatureDetector> Detectors { get; }
}
