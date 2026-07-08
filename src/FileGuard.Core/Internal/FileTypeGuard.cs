using FileGuard.Core.Abstractions;
using FileGuard.Core.Models;

namespace FileGuard.Core.Internal;

/// <summary>Default implementation of <see cref="IFileTypeGuard"/>.</summary>
public sealed class FileTypeGuard : IFileTypeGuard
{
    private readonly ISignatureDetectorRegistry _registry;
    private readonly FileGuardOptions _options;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="registry"></param>
    /// <param name="options"></param>
    /// <exception cref="ArgumentNullException"></exception>
    public FileTypeGuard(ISignatureDetectorRegistry registry, FileGuardOptions options)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// 
    /// </summary>
    public IReadOnlyCollection<IFileSignatureDetector> Detectors => _registry.All;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="content"></param>
    /// <param name="fileName"></param>
    /// <param name="allowedExtensions"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="NotSupportedException"></exception>
    public async Task<FileValidationResult> ValidateAsync(
        Stream content,
        string? fileName,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (!content.CanSeek)
        {
            throw new NotSupportedException(
                "FileGuard requires a seekable stream because it needs to read the header and then " +
                "restore the position for the caller. Wrap non-seekable streams in a buffered/seekable " +
                "stream (e.g. copy into a MemoryStream) before calling ValidateAsync.");
        }

        var allowedSet = NormalizeExtensions(allowedExtensions);

        string? declaredExtension = null;

        if (fileName is not null)
        {
            declaredExtension = GetExtension(fileName);

            if (string.IsNullOrEmpty(declaredExtension))
            {
                return FileValidationResult.Failure(
                    FileValidationErrorCode.MissingExtension,
                    $"File \"{fileName}\" has no extension.");
            }

            if (allowedSet.Count > 0 && !allowedSet.Contains(declaredExtension))
            {
                return FileValidationResult.Failure(
                    FileValidationErrorCode.ExtensionNotAllowed,
                    $"Extension \"{declaredExtension}\" is not in the list of allowed extensions.",
                    declaredExtension);
            }
        }

        var originalPosition = content.Position;
        content.Position = 0;

        try
        {
            if (content.Length == 0)
            {
                return FileValidationResult.Failure(
                    FileValidationErrorCode.EmptyFile,
                    "File is empty.",
                    declaredExtension);
            }

            var header = await ReadHeaderAsync(content, _options.MaxHeaderBytesToRead, cancellationToken)
                .ConfigureAwait(false);

            content.Position = 0;

            IFileSignatureDetector? confirmed = null;
            var anyHeaderMatched = false;

            foreach (var detector in _registry.All)
            {
                if (!detector.IsHeaderMatch(header))
                {
                    continue;
                }

                anyHeaderMatched = true;

                content.Position = 0;
                var deepOk = detector.ValidateContent(content);
                content.Position = 0;

                if (!deepOk) continue;
                confirmed = detector;
                break;
            }

            if (confirmed is null)
            {
                if (anyHeaderMatched)
                {
                    return FileValidationResult.Failure(
                        FileValidationErrorCode.DeepValidationFailed,
                        "File header matched a known format but its internal structure could not be confirmed.",
                        declaredExtension);
                }

                if (_options.RejectUnknownSignatures)
                {
                    return FileValidationResult.Failure(
                        FileValidationErrorCode.UnknownSignature,
                        "File content does not match any recognized/allowed file signature.",
                        declaredExtension);
                }

                // Unknown signatures are tolerated per configuration: pass extension-only validation.
                return FileValidationResult.Success(declaredExtension, "UNKNOWN", "application/octet-stream");
            }

            var detectedTypeAllowed = allowedSet.Count == 0 ||
                                      confirmed.Extensions.Any(ext => allowedSet.Contains(ext));

            if (!detectedTypeAllowed)
            {
                return FileValidationResult.Failure(
                    FileValidationErrorCode.SignatureNotAllowed,
                    $"File content was identified as {confirmed.TypeName}, which is not in the list of allowed types.",
                    declaredExtension,
                    confirmed.TypeName,
                    confirmed.MimeType);
            }

            if (declaredExtension is not null &&
                _options.EnforceExtensionMatchesSignature &&
                !confirmed.Extensions.Contains(declaredExtension))
            {
                return FileValidationResult.Failure(
                    FileValidationErrorCode.ExtensionSignatureMismatch,
                    $"Declared extension \"{declaredExtension}\" does not match the detected content type ({confirmed.TypeName}).",
                    declaredExtension,
                    confirmed.TypeName,
                    confirmed.MimeType);
            }

            return FileValidationResult.Success(declaredExtension, confirmed.TypeName, confirmed.MimeType);
        }
        finally
        {
            content.Position = originalPosition;
        }
    }

    private static async Task<byte[]> ReadHeaderAsync(Stream stream, int maxBytes, CancellationToken cancellationToken)
    {
        var bytesToRead = (int)Math.Min(maxBytes, stream.Length);
        var buffer = new byte[bytesToRead];

        var totalRead = 0;
        while (totalRead < bytesToRead)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(totalRead, bytesToRead - totalRead), cancellationToken)
                .ConfigureAwait(false);

            if (read == 0)
            {
                break;
            }

            totalRead += read;
        }

        return totalRead == buffer.Length ? buffer : buffer[..totalRead];
    }

    private static string GetExtension(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        return ext.ToLowerInvariant();
    }

    private static HashSet<string> NormalizeExtensions(IEnumerable<string> extensions)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        string trimmed;
        foreach (var raw in extensions ?? [])
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            trimmed = raw.Trim().ToLowerInvariant();
            set.Add(trimmed.StartsWith('.') ? trimmed : "." + trimmed);
        }

        return set;
    }
}
