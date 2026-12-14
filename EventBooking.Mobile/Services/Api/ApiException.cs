using System.Net;

namespace EventBooking.Mobile.Services.Api;

/// <summary>
/// A failed API call, turned into a message that is safe and useful to show to the user.
/// ViewModels show <see cref="Exception.Message"/>; the other properties let them react
/// to specific cases (for example reloading seats after a 409).
/// </summary>
public sealed class ApiException : Exception
{
    public ApiException(string message, HttpStatusCode? statusCode = null,
        IReadOnlyDictionary<string, string[]>? errors = null, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    /// <summary>Null when the server could not be reached at all.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>Validation errors per field (400), empty otherwise.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsNetworkError => StatusCode is null;
    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;
    public bool IsForbidden => StatusCode == HttpStatusCode.Forbidden;
    public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
    public bool IsConflict => StatusCode == HttpStatusCode.Conflict;

    public const string NetworkMessage = "Can't reach the server. Check your internet connection and try again.";
    public const string TimeoutMessage = "The server took too long to answer. Please try again.";
    public const string SessionExpiredMessage = "Your session has expired. Please sign in again.";

    /// <summary>The fallback message when the server sent no detail.</summary>
    public static string DefaultMessage(HttpStatusCode status) => status switch
    {
        HttpStatusCode.BadRequest => "Some of the information you entered isn't valid.",
        HttpStatusCode.Unauthorized => SessionExpiredMessage,
        HttpStatusCode.Forbidden => "You don't have permission to do this.",
        HttpStatusCode.NotFound => "We couldn't find what you were looking for. It may have been removed.",
        HttpStatusCode.Conflict => "This was changed in the meantime. Refresh and try again.",
        HttpStatusCode.RequestEntityTooLarge => "The file is too large.",
        HttpStatusCode.TooManyRequests => "Too many requests. Wait a moment and try again.",
        >= HttpStatusCode.InternalServerError => "Something went wrong on the server. Please try again later.",
        _ => "Something went wrong. Please try again.",
    };
}
