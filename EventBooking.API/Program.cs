using System.Text.Json.Serialization;
using EventBooking.Business;
using EventBooking.Data;

var builder = WebApplication.CreateBuilder(args);

// Layers
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddBusinessLayer();

// API
// Enums travel as strings ("Confirmed", not 1) so the mobile DTOs stay readable and stable.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "EventBooking API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
