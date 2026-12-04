using EventBooking.Business;
using EventBooking.Data;

var builder = WebApplication.CreateBuilder(args);

// Layers
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddBusinessLayer();

// API
builder.Services.AddControllers();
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
