using System.Collections.Concurrent;
using FileGuard.Core.Abstractions;

namespace FileGuard.Core.Internal;

/// <summary>Default, thread-safe implementation of <see cref="ISignatureDetectorRegistry"/>.</summary>
public sealed class SignatureDetectorRegistry : ISignatureDetectorRegistry
{
    // key: lower-cased extension including leading dot -> detector.
    private readonly ConcurrentDictionary<string, IFileSignatureDetector> _byExtension = new();

    public void Register(IFileSignatureDetector detector)
    {
        ArgumentNullException.ThrowIfNull(detector);

        foreach (string ext in detector.Extensions)
        {
            _byExtension[Normalize(ext)] = detector;
        }
    }

    public IReadOnlyCollection<IFileSignatureDetector> All =>
        _byExtension.Values.Distinct().ToArray();

    public IReadOnlyCollection<IFileSignatureDetector> GetByExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return Array.Empty<IFileSignatureDetector>();
        }

        return _byExtension.TryGetValue(Normalize(extension), out IFileSignatureDetector? detector)
            ? new[] { detector }
            : Array.Empty<IFileSignatureDetector>();
    }

    private static string Normalize(string extension)
    {
        string trimmed = extension.Trim().ToLowerInvariant();
        return trimmed.StartsWith('.') ? trimmed : "." + trimmed;
    }
}
