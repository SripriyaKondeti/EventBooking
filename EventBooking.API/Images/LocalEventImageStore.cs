using EventBooking.Business.Images;
using Microsoft.Extensions.FileProviders;

namespace EventBooking.API.Images;

/// <summary>
/// Keeps uploaded event banners as files in a folder on the server and serves them at /uploads/events/...
/// The folder is "Uploads:Path" from configuration, or "uploads" next to the app.
/// </summary>
public sealed class LocalEventImageStore(UploadsFolder folder, IHttpContextAccessor http) : IEventImageStore
{
    public const string RequestPath = "/uploads";
    private const string SubFolder = "events";

    public async Task<string> SaveAsync(ReadOnlyMemory<byte> content, string extension, CancellationToken ct = default)
    {
        // Random name: nothing from the client ends up in the path.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(folder.Path, SubFolder);
        Directory.CreateDirectory(directory);

        await using (var file = new FileStream(Path.Combine(directory, fileName), FileMode.CreateNew, FileAccess.Write))
            await file.WriteAsync(content, ct);

        // Absolute URL, so the mobile app can load it directly (the event form only accepts http(s) URLs).
        var request = http.HttpContext?.Request
                      ?? throw new InvalidOperationException("Images can only be saved during a request.");
        return $"{request.Scheme}://{request.Host}{request.PathBase}{RequestPath}/{SubFolder}/{fileName}";
    }

    public void DeleteIfOwned(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return;

        // Only ".../uploads/events/<guid>.<ext>" is ours; the host is ignored because it can differ
        // (localhost vs 10.0.2.2 from the Android emulator).
        var marker = $"{RequestPath}/{SubFolder}/";
        var index = uri.AbsolutePath.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return;

        var fileName = uri.AbsolutePath[(index + marker.Length)..];
        var extension = Path.GetExtension(fileName);
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _) ||
            extension is not (".jpg" or ".png" or ".webp"))
            return; // also rules out "..", slashes and anything else odd

        try
        {
            File.Delete(Path.Combine(folder.Path, SubFolder, fileName));
        }
        catch (IOException)
        {
            // A leftover file is harmless; the event no longer points at it.
        }
    }
}

/// <summary>The absolute folder that holds uploads.</summary>
public sealed record UploadsFolder(string Path);

public static class UploadsSetup
{
    public static IServiceCollection AddEventImageUploads(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment env)
    {
        var configured = configuration["Uploads:Path"];
        var path = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(env.ContentRootPath, "uploads")
            : configured);
        Directory.CreateDirectory(path);

        services.AddSingleton(new UploadsFolder(path));
        services.AddHttpContextAccessor();
        services.AddScoped<IEventImageStore, LocalEventImageStore>();
        return services;
    }

    /// <summary>Serves the upload folder publicly at /uploads (banners are public, like the events).</summary>
    public static WebApplication UseEventImageUploads(this WebApplication app)
    {
        var folder = app.Services.GetRequiredService<UploadsFolder>();
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(folder.Path),
            RequestPath = LocalEventImageStore.RequestPath,
            OnPrepareResponse = ctx =>
            {
                // Never let a browser guess a different type than the one we checked.
                ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
                ctx.Context.Response.Headers.CacheControl = "public, max-age=86400";
            },
        });
        return app;
    }
}
