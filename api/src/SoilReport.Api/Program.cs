using System.Text.Json;
using System.Threading.RateLimiting;
using Anthropic;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.EntityFrameworkCore;
using SoilReport.Api.Contracts;
using SoilReport.Api.Infrastructure;
using SoilReport.Application;
using SoilReport.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Telemetry is opt-in: only wired when a connection string is supplied by the environment.
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddExceptionHandler<ExplainExceptionHandler>();

var referenceDataPath = builder.Configuration["ReferenceData:FilePath"]
    ?? throw new InvalidOperationException("Configuration 'ReferenceData:FilePath' is required.");
builder.Services.AddSingleton<IReferenceDataProvider>(_ =>
    new JsonFileReferenceDataProvider(Path.Combine(AppContext.BaseDirectory, referenceDataPath)));

var sampleFieldsPath = builder.Configuration["SampleFields:Directory"]
    ?? throw new InvalidOperationException("Configuration 'SampleFields:Directory' is required.");
builder.Services.AddSingleton(_ => new SampleFields(Path.Combine(AppContext.BaseDirectory, sampleFieldsPath)));

// The connection string comes from the environment (a Key Vault reference in Azure). The API never applies migrations.
var sqlConnection = builder.Configuration.GetConnectionString("SoilReport")
    ?? throw new InvalidOperationException("Connection string 'SoilReport' (ConnectionStrings__SoilReport) is required.");
builder.Services.AddDbContext<SoilReportDbContext>(o => o.UseSqlServer(sqlConnection));
builder.Services.AddSingleton(TimeProvider.System);

// The AI explanation is optional: without a key the app runs and only POST /api/reports/explain answers 503.
var anthropicKey = builder.Configuration["Anthropic:ApiKey"] ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
if (string.IsNullOrWhiteSpace(anthropicKey))
{
    builder.Services.AddSingleton<IReportExplainer, UnconfiguredReportExplainer>();
}
else
{
    builder.Services.AddSingleton<IAnthropicClient>(_ => new AnthropicClient { ApiKey = anthropicKey });
    builder.Services.AddSingleton<IReportExplainer, ClaudeReportExplainer>();
}
builder.Services.AddScoped<IReportRepository, EfReportRepository>();
builder.Services.AddScoped<SoilReportService>();

// Each explain call is a paid model call, so that route alone has one global budget shared by every caller (fixed window, values from configuration).
// Only the web server calls this API, so a per-client key would not tell visitors apart; per-user limits belong at the public edge.
const string ExplainRateLimitPolicy = "explain-budget";
const string ExplainBudgetPartition = "explain-budget";
const string ExplainRateLimitedTitle = "Too many summary requests, try again in a minute";
var explainPermitLimit = builder.Configuration.GetValue<int?>("RateLimit:ExplainBudget:PermitLimit")
    ?? throw new InvalidOperationException("Configuration 'RateLimit:ExplainBudget:PermitLimit' is required.");
var explainWindowSeconds = builder.Configuration.GetValue<int?>("RateLimit:ExplainBudget:WindowSeconds")
    ?? throw new InvalidOperationException("Configuration 'RateLimit:ExplainBudget:WindowSeconds' is required.");
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy(ExplainRateLimitPolicy, context =>
    {
        return RateLimitPartition.GetFixedWindowLimiter(ExplainBudgetPartition, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = explainPermitLimit,
            Window = TimeSpan.FromSeconds(explainWindowSeconds),
            QueueLimit = 0,
        });
    });
    o.OnRejected = async (context, _) =>
    {
        await Results.Problem(title: ExplainRateLimitedTitle, statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(context.HttpContext);
    };
});

const string WebCorsPolicy = "web";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(WebCorsPolicy, p =>
{
    if (allowedOrigins.Length > 0) p.WithOrigins(allowedOrigins).AllowAnyHeader().WithMethods("GET", "POST");
}));

var app = builder.Build();

// Fail at startup, not on the first request, if reference data or sample fields are missing or incomplete.
app.Services.GetRequiredService<IReferenceDataProvider>();
app.Services.GetRequiredService<SampleFields>();

app.UseExceptionHandler();
app.UseCors(WebCorsPolicy);
app.UseRateLimiter();

app.MapOpenApi();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// Calculate only: nothing is persisted.
app.MapPost("/api/reports", (ReportRequest request, SoilReportService service) =>
    Results.Ok(ReportResponse.From(service.Generate(request))));

// Explain: recompute server-side (client numbers are never trusted), ask the model to explain it, and reject any
// summary that states a number the model was not shown. The model sees computed fields only (no field name). Nothing is persisted.
app.MapPost("/api/reports/explain", async (ReportRequest request, SoilReportService service, IReportExplainer explainer, CancellationToken ct) =>
{
    var report = ReportResponse.From(service.Generate(request));
    var modelInputJson = JsonSerializer.Serialize(ExplainInput.From(report), JsonSerializerOptions.Web);
    var explanation = await explainer.ExplainAsync(modelInputJson, ct);
    var unsupported = SummaryNumberCheck.FindUnsupportedNumbers(explanation.Summary, modelInputJson);
    if (unsupported.Count > 0) throw new SummaryNumberCheckException(unsupported[0]);
    return Results.Ok(new ExplainResponse(report, explanation.Summary, explanation.Model));
}).RequireRateLimiting(ExplainRateLimitPolicy);

app.MapPost("/reports", async (ReportRequest request, SoilReportService service, CancellationToken ct) =>
{
    var saved = await service.SaveAsync(request, ct);
    return Results.Created($"/reports/{saved.Id}", SavedReportResponse.From(saved));
});

app.MapGet("/reports", async (SoilReportService service, CancellationToken ct) =>
    Results.Ok((await service.ListRecentAsync(ct)).Select(ReportSummaryResponse.From)));

app.MapGet("/reports/{id:guid}", async (Guid id, SoilReportService service, CancellationToken ct) =>
    await service.GetAsync(id, ct) is { } saved
        ? Results.Ok(SavedReportResponse.From(saved))
        : Results.Problem(title: "Report not found.", detail: $"No saved report has id {id}.", statusCode: StatusCodes.Status404NotFound));

// What a client may put in a request: the configured nutrients, regions and crops (so forms need no hard-coded lists).
app.MapGet("/reference-options", (IReferenceDataProvider provider) =>
{
    var data = provider.Get();
    return Results.Ok(new { nutrients = data.Nutrients, regions = data.Regions, crops = data.Crops });
});

app.MapGet("/sample-fields/{name}", (string name, SampleFields samples) =>
    samples.TryGet(name, out var request)
        ? Results.Ok(request)
        : Results.Problem(title: "Sample field not found.", detail: $"No sample field named '{name}'.", statusCode: StatusCodes.Status404NotFound));

app.Run();

public partial class Program;
