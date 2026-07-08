using FileGuard.Core.Abstractions;
using FileGuard.Core.Detectors;
using FileGuard.Core.Internal;
using FileGuard.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace FileGuard.AspNetCore;

/// <summary>Internal helper implementing <see cref="IFileGuardDetectorBuilder"/> against a registry instance.</summary>
internal sealed class FileGuardDetectorBuilder : IFileGuardDetectorBuilder
{
    private readonly ISignatureDetectorRegistry _registry;

    public FileGuardDetectorBuilder(ISignatureDetectorRegistry registry) => _registry = registry;

    public IFileGuardDetectorBuilder AddDetector(IFileSignatureDetector detector)
    {
        _registry.Register(detector);
        return this;
    }

    public IFileGuardDetectorBuilder AddDetector<T>() where T : IFileSignatureDetector, new()
    {
        _registry.Register(new T());
        return this;
    }
}

/// <summary>DI registration entry point for FileGuard.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers FileGuard services: <see cref="ISignatureDetectorRegistry"/>, <see cref="IFileTypeGuard"/>
    /// (both singleton) and <see cref="IUploadFileGuard"/> (scoped convenience wrapper for ASP.NET Core
    /// upload types). The five built-in detectors (JPEG, PNG, PDF, DOCX, XLSX) are registered
    /// automatically; use <paramref name="configureDetectors"/> to add more (own code or 3rd-party
    /// NuGet packages implementing <see cref="IFileSignatureDetector"/>), and
    /// <paramref name="configureOptions"/> to tweak strictness/behavior.
    /// </summary>
    public static IServiceCollection AddFileGuard(
        this IServiceCollection services,
        Action<FileGuardOptions>? configureOptions = null,
        Action<IFileGuardDetectorBuilder>? configureDetectors = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new FileGuardOptions();
        configureOptions?.Invoke(options);

        var registry = new SignatureDetectorRegistry();
        RegisterBuiltInDetectors(registry);

        configureDetectors?.Invoke(new FileGuardDetectorBuilder(registry));

        services.AddSingleton(options);
        services.AddSingleton<ISignatureDetectorRegistry>(registry);
        services.AddSingleton<IFileTypeGuard>(sp =>
            new FileTypeGuard(sp.GetRequiredService<ISignatureDetectorRegistry>(), sp.GetRequiredService<FileGuardOptions>()));
        services.AddScoped<IUploadFileGuard, UploadFileGuard>();

        return services;
    }

    private static void RegisterBuiltInDetectors(ISignatureDetectorRegistry registry)
    {
        registry.Register(new JpegSignatureDetector());
        registry.Register(new PngSignatureDetector());
        registry.Register(new PdfSignatureDetector());
        registry.Register(new DocxSignatureDetector());
        registry.Register(new XlsxSignatureDetector());
    }
}
