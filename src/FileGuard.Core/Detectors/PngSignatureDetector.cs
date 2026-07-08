using FileGuard.Core.Abstractions;

namespace FileGuard.Core.Detectors;

/// <summary>
/// PNG. Fixed 8-byte signature: 89 50 4E 47 0D 0A 1A 0A.
/// The non-ASCII first byte plus mixed line-ending bytes are a deliberate defensive design so that
/// text-mode FTP transfers or accidental "view as text" corrupt the header in a detectable way.
/// </summary>
public sealed class PngSignatureDetector : IFileSignatureDetector
{
    private static readonly byte[] Magic = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    public string TypeName => "PNG";

    public IReadOnlyCollection<string> Extensions { get; } = new[] { ".png" };

    public string MimeType => "image/png";

    public int MinHeaderBytes => 8;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        return header.Length >= Magic.Length && header[..Magic.Length].SequenceEqual(Magic);
    }
}
