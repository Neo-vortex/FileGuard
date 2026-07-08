namespace FileGuard.Core.Models;

/// <summary>Global options for FileGuard behavior.</summary>
public sealed class FileGuardOptions
{
    /// <summary>
    /// Maximum number of header bytes ever read from a stream to run signature detection.
    /// Kept small on purpose: only the leading bytes of a file are needed for magic-number checks.
    /// Default: 64 bytes, which is enough for every built-in detector.
    /// </summary>
    public int MaxHeaderBytesToRead { get; set; } = 64;

    /// <summary>
    /// When true (default), if the declared file extension and the signature detected from the
    /// file's actual bytes disagree, validation fails with <see cref="FileValidationErrorCode.ExtensionSignatureMismatch"/>.
    /// Set to false to only enforce that the content matches *some* allowed type, ignoring the extension mismatch.
    /// </summary>
    public bool EnforceExtensionMatchesSignature { get; set; } = true;

    /// <summary>
    /// When true (default), an unrecognized/unknown signature is always rejected even if extension checking
    /// is disabled by the caller. This is the main defense against extension spoofing.
    /// </summary>
    public bool RejectUnknownSignatures { get; set; } = true;
}
