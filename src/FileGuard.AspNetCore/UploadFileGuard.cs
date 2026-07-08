using FileGuard.Core.Abstractions;
using FileGuard.Core.Models;
using Microsoft.AspNetCore.Http;

namespace FileGuard.AspNetCore;

/// <inheritdoc cref="IUploadFileGuard"/>
public sealed class UploadFileGuard : IUploadFileGuard
{
    private readonly IFileTypeGuard _guard;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="guard"></param>
    /// <exception cref="ArgumentNullException"></exception>
    public UploadFileGuard(IFileTypeGuard guard)
    {
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
    }

    public async Task<FileValidationResult> ValidateAsync(
        IFormFile file,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length == 0)
        {
            return FileValidationResult.Failure(
                FileValidationErrorCode.EmptyFile,
                $"File \"{file.FileName}\" is empty.");
        }

        await using Stream stream = file.OpenReadStream();

        // IFormFile.OpenReadStream() is seekable for both in-memory and disk-buffered uploads
        // (FileBufferingReadStream), which is what FileGuard requires.
        return await _guard.ValidateAsync(stream, file.FileName, allowedExtensions, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FileValidationResult>> ValidateAsync(
        IFormFileCollection files,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        return await ValidateAsync((IEnumerable<IFormFile>)files, allowedExtensions, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<FileValidationResult>> ValidateAsync(
        IEnumerable<IFormFile> files,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        // Materialize the allow-list once so we don't re-enumerate a lazy sequence per file.
        string[] allowedExtensionsArray = allowedExtensions?.ToArray() ?? Array.Empty<string>();

        var results = new List<FileValidationResult>();

        foreach (IFormFile file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await ValidateAsync(file, allowedExtensionsArray, cancellationToken).ConfigureAwait(false));
        }

        return results;
    }

    public Task<FileValidationResult> ValidateAsync(
        Stream content,
        string? fileName,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.CanSeek)
        {
            return _guard.ValidateAsync(content, fileName, allowedExtensions, cancellationToken);
        }

        // Non-seekable streams (e.g. raw request body streams) are buffered into memory first,
        // since FileGuard needs to read the header and then reset the position.
        return ValidateBufferedAsync(content, fileName, allowedExtensions, cancellationToken);
    }

    public Task<FileValidationResult> ValidateAsync(
        byte[] content,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Length == 0)
        {
            return Task.FromResult(FileValidationResult.Failure(
                FileValidationErrorCode.EmptyFile,
                "Byte array payload is empty."));
        }

        using var stream = new MemoryStream(content, writable: false);

        // No file name for a raw byte[] -> no extension to check, content/signature only.
        return _guard.ValidateAsync(stream, fileName: null, allowedExtensions, cancellationToken);
    }

    private async Task<FileValidationResult> ValidateBufferedAsync(
        Stream content,
        string? fileName,
        IEnumerable<string> allowedExtensions,
        CancellationToken cancellationToken)
    {
        using var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, cancellationToken).ConfigureAwait(false);
        buffered.Position = 0;

        return await _guard.ValidateAsync(buffered, fileName, allowedExtensions, cancellationToken)
            .ConfigureAwait(false);
    }
}
