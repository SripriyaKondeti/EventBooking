namespace EventBooking.Mobile.Services;

/// <summary>A file the user picked, opened for reading.</summary>
public sealed record PickedFile(string FileName, string ContentType, Func<Task<Stream>> OpenReadAsync);

/// <summary>Lets ViewModels ask for an image file without referencing MAUI's FilePicker (camera is not used).</summary>
public interface IFilePickerService
{
    /// <summary>Null when the user cancelled.</summary>
    Task<PickedFile?> PickImageAsync();
}

public sealed class MauiFilePickerService : IFilePickerService
{
    public async Task<PickedFile?> PickImageAsync()
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Choose a banner image (JPEG, PNG or WebP, max 2 MB)",
            FileTypes = FilePickerFileType.Images,
        });
        if (result is null) return null;

        var contentType = string.IsNullOrEmpty(result.ContentType) ? GuessContentType(result.FileName) : result.ContentType;
        return new PickedFile(result.FileName, contentType, result.OpenReadAsync);
    }

    private static string GuessContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };
}
