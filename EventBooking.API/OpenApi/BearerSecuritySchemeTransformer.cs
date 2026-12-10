using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EventBooking.API.OpenApi;

/// <summary>Adds the "Bearer" scheme so Swagger UI shows an Authorize button for the JWT.</summary>
internal sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Info.Title = "EventBooking API";
        document.Info.Description =
            "Log in with POST /api/v1/auth/login, copy accessToken, click Authorize and paste it (without 'Bearer ').";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Access token from /api/v1/auth/login or /api/v1/auth/refresh.",
        };

        // Sent on every call from Swagger UI; public endpoints simply ignore it.
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = [],
        });

        return Task.CompletedTask;
    }
}
