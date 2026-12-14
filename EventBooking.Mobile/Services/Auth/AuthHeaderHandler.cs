using System.Net;
using System.Net.Http.Headers;

namespace EventBooking.Mobile.Services.Auth;

/// <summary>
/// Sits in the HttpClient pipeline of every API call: attaches "Authorization: Bearer ...",
/// and on a 401 refreshes the tokens once and repeats the request.
/// </summary>
public sealed class AuthHeaderHandler(ITokenRefresher tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = await tokens.GetValidAccessTokenAsync(ct);
        if (token is null)
            return await base.SendAsync(request, ct); // signed out: public endpoints still work

        // Keep a copy of the body: a request can only be sent once, so a retry needs a clone.
        byte[]? body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(ct);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, ct);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        if (!await tokens.TryRefreshAsync(token, ct))
            return response; // session over; the caller shows "please sign in again"

        var newToken = await tokens.GetValidAccessTokenAsync(ct);
        if (newToken is null)
            return response;

        response.Dispose();
        using var retry = Clone(request, body);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
        return await base.SendAsync(retry, ct);
    }

    private static HttpRequestMessage Clone(HttpRequestMessage original, byte[]? body)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri) { Version = original.Version };
        foreach (var header in original.Headers.Where(h => h.Key != "Authorization"))
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        if (body is not null && original.Content is not null)
        {
            clone.Content = new ByteArrayContent(body);
            foreach (var header in original.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        return clone;
    }
}
