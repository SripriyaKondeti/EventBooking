using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EventBooking.Mobile.Services.Api;

/// <summary>Typed JSON calls to the EventBooking API. Every failure becomes an <see cref="ApiException"/>.</summary>
public interface IApiClient
{
    Task<T> GetAsync<T>(string path, CancellationToken ct = default);
    Task<T> PostAsync<T>(string path, object? body, CancellationToken ct = default);
    Task PostAsync(string path, object? body, CancellationToken ct = default);
    Task<T> PutAsync<T>(string path, object body, CancellationToken ct = default);

    /// <summary>multipart/form-data upload with one file in the field "file".</summary>
    Task<T> UploadAsync<T>(string path, Stream content, string fileName, string contentType, CancellationToken ct = default);
}

public sealed class ApiClient(HttpClient http) : IApiClient
{
    /// <summary>Same conventions as the API: camelCase and enums as strings.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<T> GetAsync<T>(string path, CancellationToken ct = default) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Get, path), ct);

    public Task<T> PostAsync<T>(string path, object? body, CancellationToken ct = default) =>
        SendAsync<T>(() => WithBody(HttpMethod.Post, path, body), ct);

    public async Task PostAsync(string path, object? body, CancellationToken ct = default)
    {
        using var response = await SendRawAsync(WithBody(HttpMethod.Post, path, body), ct);
    }

    public Task<T> PutAsync<T>(string path, object body, CancellationToken ct = default) =>
        SendAsync<T>(() => WithBody(HttpMethod.Put, path, body), ct);

    public Task<T> UploadAsync<T>(string path, Stream content, string fileName, string contentType, CancellationToken ct = default) =>
        SendAsync<T>(() =>
        {
            var file = new StreamContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            return new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = new MultipartFormDataContent { { file, "file", fileName } },
            };
        }, ct);

    private async Task<T> SendAsync<T>(Func<HttpRequestMessage> create, CancellationToken ct)
    {
        using var response = await SendRawAsync(create(), ct);
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(Json, ct)
                   ?? throw new ApiException("The server sent an empty answer.", response.StatusCode);
        }
        catch (JsonException ex)
        {
            throw new ApiException("The server sent an answer the app doesn't understand.", response.StatusCode, inner: ex);
        }
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            using (request)
                response = await http.SendAsync(request, ct);
        }
        catch (ApiException)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // the caller cancelled; not an error to show
        }
        catch (OperationCanceledException ex)
        {
            throw new ApiException(ApiException.TimeoutMessage, inner: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(ApiException.NetworkMessage, inner: ex);
        }

        if (response.IsSuccessStatusCode)
            return response;

        using (response)
            throw await ToExceptionAsync(response, ct);
    }

    /// <summary>Reads the API's ProblemDetails body (title, detail, errors) into a readable message.</summary>
    public static async Task<ApiException> ToExceptionAsync(HttpResponseMessage response, CancellationToken ct = default)
    {
        var status = response.StatusCode;
        ProblemBody? problem = null;
        try
        {
            if (response.Content.Headers.ContentLength is not 0)
                problem = await response.Content.ReadFromJsonAsync<ProblemBody>(Json, ct);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Not JSON (for example an HTML error page from a proxy): use the default message.
        }

        var errors = problem?.Errors ?? new Dictionary<string, string[]>();

        // 401 always means "sign in again" to the user, whatever the server's wording.
        string message;
        if (status == HttpStatusCode.Unauthorized && problem?.Detail is null)
            message = ApiException.SessionExpiredMessage;
        else if (!string.IsNullOrWhiteSpace(problem?.Detail))
            message = problem.Detail;
        else if (errors.Count > 0)
            message = string.Join(Environment.NewLine, errors.SelectMany(e => e.Value).Distinct());
        else // never show raw server titles; they are not written for users
            message = ApiException.DefaultMessage(status);

        return new ApiException(message, status, errors);
    }

    private static HttpRequestMessage WithBody(HttpMethod method, string path, object? body) => new(method, path)
    {
        Content = body is null ? null : JsonContent.Create(body, body.GetType(), options: Json),
    };

    private sealed record ProblemBody(string? Title, string? Detail, int? Status, Dictionary<string, string[]>? Errors);
}
