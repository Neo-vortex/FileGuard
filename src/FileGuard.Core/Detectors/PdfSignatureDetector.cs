using System.Text;
using FileGuard.Core.Abstractions;

namespace FileGuard.Core.Detectors;

/// <summary>
/// PDF. Files start with the ASCII string "%PDF-" (25 50 44 46 2D) followed by the version number,
/// e.g. "%PDF-1.7".
/// </summary>
public sealed class PdfSignatureDetector : IFileSignatureDetector
{
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("%PDF-");

    public string TypeName => "PDF";

    public IReadOnlyCollection<string> Extensions { get; } = new[] { ".pdf" };

    public string MimeType => "application/pdf";

    public int MinHeaderBytes => 5;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        return header.Length >= Magic.Length && header[..Magic.Length].SequenceEqual(Magic);
    }
}
