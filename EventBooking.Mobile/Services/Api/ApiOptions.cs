namespace EventBooking.Mobile.Services.Api;

/// <summary>
/// "Api" section of appsettings.json (embedded in the app). The base URL is configuration,
/// not code, so it can point at a different machine without a code change.
/// </summary>
public sealed class ApiOptions
{
    public const string SectionName = "Api";

    /// <summary>Used on Windows, iOS and Mac (the API on the same machine).</summary>
    public string BaseUrl { get; set; } = "http://localhost:5087/api/v1/";

    /// <summary>The Android emulator reaches the host machine at 10.0.2.2, not localhost.</summary>
    public string? AndroidBaseUrl { get; set; }

    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>The URL for this platform, always ending with "/" so relative paths append correctly.</summary>
    public Uri ResolveBaseUri(bool isAndroid)
    {
        var url = isAndroid && !string.IsNullOrWhiteSpace(AndroidBaseUrl) ? AndroidBaseUrl : BaseUrl;
        if (!url.EndsWith('/')) url += "/";
        return new Uri(url, UriKind.Absolute);
    }
}
