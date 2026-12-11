using System.Text.Json.Serialization;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using SoilReport.Api.Contracts;
using SoilReport.Api.Infrastructure;
using SoilReport.Application;

var builder = WebApplication.CreateBuilder(args);

// Telemetry is opt-in: only wired when a connection string is supplied by the environment.
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();

var pricesPath = builder.Configuration["Prices:FilePath"]
    ?? throw new InvalidOperationException("Configuration 'Prices:FilePath' is required.");
builder.Services.AddSingleton<INutrientPriceProvider>(_ =>
    new JsonFilePriceProvider(Path.Combine(AppContext.BaseDirectory, pricesPath)));
builder.Services.AddScoped<SoilReportService>();

const string WebCorsPolicy = "web";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(WebCorsPolicy, p =>
{
    if (allowedOrigins.Length > 0) p.WithOrigins(allowedOrigins).AllowAnyHeader().WithMethods("GET", "POST");
}));

var app = builder.Build();

// Fail at startup, not on the first request, if prices are missing or incomplete.
app.Services.GetRequiredService<INutrientPriceProvider>();

app.UseExceptionHandler();
app.UseCors(WebCorsPolicy);

app.MapOpenApi();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapPost("/api/reports", (ReportRequest request, SoilReportService service) =>
    Results.Ok(ReportResponse.From(service.Generate(request))));

app.Run();

public partial class Program;
