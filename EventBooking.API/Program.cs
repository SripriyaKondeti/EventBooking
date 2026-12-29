using System.Text.Json.Serialization;
using EventBooking.API.Auth;
using EventBooking.API.Images;
using EventBooking.API.Middleware;
using EventBooking.API.OpenApi;
using EventBooking.Business;
using EventBooking.Data;

var builder = WebApplication.CreateBuilder(args);

// Layers
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddBusinessLayer();

// Authentication (JWT) and authorization (roles). Every endpoint needs a token unless it says [AllowAnonymous].
builder.Services.AddJwtAuth(builder.Configuration);

// Uploaded event banners: saved to a folder and served at /uploads.
builder.Services.AddEventImageUploads(builder.Configuration, builder.Environment);

// Errors: every failure becomes a ProblemDetails JSON body with a traceId.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// API
// Enums travel as strings ("Confirmed", not 1) so the mobile DTOs stay readable and stable.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // gives empty 401/403/404 responses a ProblemDetails body too

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "EventBooking API v1"));
}

app.UseHttpsRedirection();
app.UseEventImageUploads();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.SeedAdminAccountAsync();
await app.SeedDemoDataAsync();

app.Run();

/// <summary>Visible to the API tests (WebApplicationFactory).</summary>
public partial class Program;
