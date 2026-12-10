namespace EventBooking.Business.Images;

/// <summary>
/// Where uploaded event banners are kept. The API implements it (files on disk, served as static files);
/// the Business layer only decides what may be stored.
/// </summary>
public interface IEventImageStore
{
    /// <summary>Saves the bytes under a new random file name and returns the public URL.</summary>
    Task<string> SaveAsync(ReadOnlyMemory<byte> content, string extension, CancellationToken ct = default);

    /// <summary>
    /// Deletes the file behind <paramref name="url"/> if it is one this store saved.
    /// External URLs (an organizer can also link any https image) are ignored.
    /// </summary>
    void DeleteIfOwned(string? url);
}

/// <summary>What an uploaded banner may be. The type is read from the file's first bytes, not its name.</summary>
public static class EventImageRules
{
    public const int MaxBytes = 2 * 1024 * 1024; // 2 MB

    /// <summary>Returns ".jpg", ".png" or ".webp", or null for anything else.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return ".jpg";
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return ".png";
        if (bytes.Length >= 12 &&
            bytes[..4].SequenceEqual("RIFF"u8) &&
            bytes[8..12].SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
