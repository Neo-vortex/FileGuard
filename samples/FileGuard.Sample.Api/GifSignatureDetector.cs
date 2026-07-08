using FileGuard.Core.Abstractions;

namespace FileGuard.Sample.Api;

/// <summary>
/// EXAMPLE ONLY — shows the pattern a third-party NuGet package (or your own code) would follow to
/// add support for a format FileGuard.Core does not ship out of the box. This is intentionally kept
/// inside the sample app rather than FileGuard.Core, per the "core + extensibility" design.
/// GIF signatures: "GIF87a" or "GIF89a" (6 ASCII bytes).
/// </summary>
public sealed class GifSignatureDetector : IFileSignatureDetector
{
    private static readonly byte[] Gif87A = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89A = "GIF89a"u8.ToArray();

    public string TypeName => "GIF";

    public IReadOnlyCollection<string> Extensions { get; } = new[] { ".gif" };

    public string MimeType => "image/gif";

    public int MinHeaderBytes => 6;

    public bool IsHeaderMatch(ReadOnlySpan<byte> header)
    {
        if (header.Length < 6)
        {
            return false;
        }

        var prefix = header[..6];
        return prefix.SequenceEqual(Gif87A) || prefix.SequenceEqual(Gif89A);
    }
}
