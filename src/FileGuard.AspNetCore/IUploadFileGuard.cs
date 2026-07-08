using FileGuard.Core.Models;
using Microsoft.AspNetCore.Http;

namespace FileGuard.AspNetCore;

/// <summary>
/// Convenience surface over <see cref="FileGuard.Core.Abstractions.IFileTypeGuard"/> that accepts the
/// shapes ASP.NET Core apps actually receive uploads in: <see cref="IFormFile"/>, collections of them,
/// raw <see cref="Stream"/>, and raw <see cref="byte[]"/> payloads.
/// </summary>
public interface IUploadFileGuard
{
    /// <summary>Validates a single uploaded form file (extension + magic-signature check).</summary>
    Task<FileValidationResult> ValidateAsync(
        IFormFile file,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);

    /// <summary>Validates every file in an <see cref="IFormFileCollection"/> (e.g. <c>Request.Form.Files</c>).</summary>
    Task<IReadOnlyList<FileValidationResult>> ValidateAsync(
        IFormFileCollection files,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);

    /// <summary>Validates an arbitrary collection of <see cref="IFormFile"/> (e.g. a model-bound <c>List&lt;IFormFile&gt;</c>).</summary>
    Task<IReadOnlyList<FileValidationResult>> ValidateAsync(
        IEnumerable<IFormFile> files,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a raw stream. Supply <paramref name="fileName"/> when you know it so the extension is
    /// checked too; pass <c>null</c> to validate content/signature only.
    /// </summary>
    Task<FileValidationResult> ValidateAsync(
        Stream content,
        string? fileName,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a raw byte array. There is no file name here, so only the content signature is
    /// checked against <paramref name="allowedExtensions"/> (mapped to their detected formats) —
    /// there is no extension to compare against.
    /// </summary>
    Task<FileValidationResult> ValidateAsync(
        byte[] content,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default);
}
