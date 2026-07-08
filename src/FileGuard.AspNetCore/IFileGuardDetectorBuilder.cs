using FileGuard.Core.Abstractions;

namespace FileGuard.AspNetCore;

/// <summary>
/// Passed into <c>AddFileGuard(...)</c> so callers (and third-party packages) can register additional
/// <see cref="IFileSignatureDetector"/> implementations alongside the five built-in ones.
/// </summary>
public interface IFileGuardDetectorBuilder
{
    /// <summary>Registers an already-constructed detector instance.</summary>
    IFileGuardDetectorBuilder AddDetector(IFileSignatureDetector detector);

    /// <summary>Registers a detector by type; it will be constructed via <c>new T()</c>.
    /// Use <see cref="AddDetector(IFileSignatureDetector)"/> instead if your detector needs constructor arguments.</summary>
    IFileGuardDetectorBuilder AddDetector<T>() where T : IFileSignatureDetector, new();
}
