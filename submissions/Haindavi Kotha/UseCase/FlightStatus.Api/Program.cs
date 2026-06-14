using System.Text.Json.Serialization;
using FlightStatus.Api.Endpoints;
using FlightStatus.Api.Normalization;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- JSON: serialise enums as strings for a stable, readable contract. ----
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ---- OpenAPI (developer experience). ----
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// ---- Provider abstraction: register both stubs against the interface. ----
//      The endpoint/service consume IEnumerable<IFlightStatusProvider>; no concrete
//      provider type is referenced outside this composition root.
builder.Services.AddSingleton<IFlightStatusProvider, AeroTrackProvider>();
builder.Services.AddSingleton<IFlightStatusProvider, QuickFlightProvider>();

// ---- Normalisation + aggregation. ----
builder.Services.AddSingleton<IFlightStatusNormalizer, FlightStatusNormalizer>();
builder.Services.AddScoped<IFlightStatusService, FlightStatusService>();

// ---- CORS for the Angular dev server. ----
const string FrontendCors = "frontend";
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()));

var app = builder.Build();

// ---- Operate: convert any unhandled exception into RFC 7807 ProblemDetails. ----
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var logger = context.RequestServices
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("FlightStatus.UnhandledException");
    logger.LogError("Unhandled exception while processing {Path}.", context.Request.Path);

    await Results.Problem(
        title: "An unexpected error occurred.",
        statusCode: StatusCodes.Status500InternalServerError)
        .ExecuteAsync(context);
}));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "Flight Status API v1"));
}

app.UseCors(FrontendCors);

app.MapFlightStatusEndpoints();

app.Run();

/// <summary>Exposed so the integration test host (WebApplicationFactory) can reference it.</summary>
public partial class Program;
