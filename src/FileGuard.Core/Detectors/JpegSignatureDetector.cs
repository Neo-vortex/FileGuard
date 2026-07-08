using FileGuard.Core.Abstractions;

namespace FileGuard.Core.Detectors;

/// <summary>
/// JPEG / JPG. All JPEG variants (JFIF, EXIF, raw) start with the 3-byte SOI+marker sequence FF D8 FF.
/// </summary>
public sealed class JpegSignatureDetector : IFileSignatureDetector
{
    private static readonly byte[] Magic = { 0xFF, 0xD8, 0xFF };

    public string TypeName => "JPEG";

    public IReadOnlyCollection<string> Extensions { get; } = new[] { ".jpg", ".jpeg" };

    public string MimeType => "image/jpeg";

    public int MinHeaderBytes => 3;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        return header.Length >= Magic.Length && header[..Magic.Length].SequenceEqual(Magic);
    }
}
