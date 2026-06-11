using FlightStatus.Api.Models;
using FlightStatus.Api.Services;

namespace FlightStatus.Api.Endpoints;

/// <summary>
/// Maps the <c>GET /flights/status</c> endpoint. The handler depends only on
/// <see cref="IFlightStatusService"/> — no concrete provider types are referenced here.
/// </summary>
public static class FlightStatusEndpoints
{
    public static IEndpointRouteBuilder MapFlightStatusEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/flights/status", GetFlightStatusAsync)
           .WithName("GetFlightStatus")
           .WithSummary("Looks up a unified flight status from the configured providers.")
           .Produces<FlightStatusResult>(StatusCodes.Status200OK)
           .ProducesValidationProblem();

        return app;
    }

    private static async Task<IResult> GetFlightStatusAsync(
        string? flightNumber,
        string? date,
        IFlightStatusService service,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("FlightStatus.Endpoint");

        if (!FlightStatusRequestValidator.TryValidate(flightNumber, date, out var parsedDate, out var errors))
        {
            logger.LogWarning("Rejected invalid request: {Errors}", string.Join("; ", errors.Keys));
            return Results.ValidationProblem(errors);
        }

        var result = await service.GetStatusAsync(flightNumber!.Trim(), parsedDate, cancellationToken);
        return Results.Ok(result);
    }
}
