namespace FileGuard.Core.Abstractions;

/// <summary>
/// Contract implemented by every file-type detector known to FileGuard.
/// Built-in detectors cover JPEG, PNG, PDF, DOCX and XLSX. Third-party packages
/// can add support for more formats (e.g. GIF, WEBP, PPTX, ZIP, ...) by implementing
/// this interface and registering it via <c>AddFileGuardDetector&lt;T&gt;()</c>.
/// </summary>
public interface IFileSignatureDetector
{
    /// <summary>Short, human readable name of the format, e.g. "PNG" or "DOCX".</summary>
    string TypeName { get; }

    /// <summary>File extensions this detector is responsible for, including the leading dot, lower-case (e.g. ".png").</summary>
    IReadOnlyCollection<string> Extensions { get; }

    /// <summary>The canonical MIME type reported for this format.</summary>
    string MimeType { get; }

    /// <summary>
    /// Minimum number of leading bytes this detector needs in order to evaluate <see cref="IsHeaderMatch"/>.
    /// FileGuard will make sure at least this many bytes (when available) are supplied.
    /// </summary>
    int MinHeaderBytes { get; }

    /// <summary>
    /// Fast, cheap check performed against the first bytes of the file ("magic number" / file signature check).
    /// Implementations must not throw for short/empty spans; simply return false.
    /// </summary>
    bool IsHeaderMatch(ReadOnlySpan<byte> header);

    /// <summary>
    /// Optional deeper structural validation, used for container formats where the leading magic bytes
    /// alone are not enough to disambiguate the real format (e.g. OOXML/DOCX/XLSX are all ZIP files).
    /// The stream position is guaranteed to be at 0 when this method is called and implementations
    /// must restore the stream position to 0 before returning (FileGuard also does this defensively).
    /// The default implementation performs no extra validation and simply returns true.
    /// </summary>
    bool ValidateContent(Stream seekableStream) => true;
}
