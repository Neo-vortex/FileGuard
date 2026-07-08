using FileGuard.AspNetCore;
using FileGuard.Core.Models;
using FileGuard.Sample.Api;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// One-line registration. Built-in detectors: JPEG/JPG, PNG, PDF, DOCX, XLSX.
// Extensibility example: register the sample GIF detector, exactly how a 3rd-party package would.
builder.Services.AddFileGuard(
    configureOptions: options =>
    {
        options.MaxHeaderBytesToRead = 64;
        options.EnforceExtensionMatchesSignature = true;
        options.RejectUnknownSignatures = true;
    },
    configureDetectors: detectors =>
    {
        detectors.AddDetector<GifSignatureDetector>();
    });

var app = builder.Build();

// ---- IFormFile ----
app.MapPost("/upload/single", async (IFormFile file, IUploadFileGuard guard) =>
{
    string[] allowed = { ".jpg", ".jpeg", ".png", ".pdf", ".docx", ".xlsx" };
    FileValidationResult result = await guard.ValidateAsync(file, allowed);
    return result.IsValid ? Results.Ok(result) : Results.BadRequest(result);
}).DisableAntiforgery();

// ---- IFormFileCollection (Request.Form.Files) ----
app.MapPost("/upload/many", async (HttpRequest request, IUploadFileGuard guard) =>
{
    string[] allowed = [".jpg", ".jpeg", ".png", ".pdf", ".docx", ".xlsx", ".gif"];
    var results = await guard.ValidateAsync(request.Form.Files, allowed);
    var allValid = results.All(r => r.IsValid);
    return allValid ? Results.Ok(results) : Results.BadRequest(results);
}).DisableAntiforgery();

// ---- Stream ----
app.MapPost("/upload/stream", async (HttpRequest request, IUploadFileGuard guard) =>
{
    string[] allowed = { ".pdf" };
    string? fileName = request.Headers["X-File-Name"];
    var result = await guard.ValidateAsync(request.Body, fileName, allowed);
    return result.IsValid ? Results.Ok(result) : Results.BadRequest(result);
}).DisableAntiforgery();

// ---- byte[] (no extension available, content/signature check only) ----
app.MapPost("/upload/bytes", async (HttpRequest request, IUploadFileGuard guard) =>
{
    using var ms = new MemoryStream();
    await request.Body.CopyToAsync(ms);
    byte[] bytes = ms.ToArray();

    string[] allowed = { ".png", ".jpg", ".jpeg" };
    FileValidationResult result = await guard.ValidateAsync(bytes, allowed);
    return result.IsValid ? Results.Ok(result) : Results.BadRequest(result);
}).DisableAntiforgery();

app.Run();
