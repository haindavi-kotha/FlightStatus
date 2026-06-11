namespace FlightStatus.Api.Models;

/// <summary>
/// The unified, client-facing result returned by <c>GET /flights/status</c>.
/// Optional fields are <c>null</c> when the winning provider does not supply them
/// (e.g. a QuickFlight result carries no gate/terminal/delay reason). See <c>spec.md</c> §4.
/// </summary>
public sealed record FlightStatusResult
{
    public required string FlightNumber { get; init; }

    /// <summary>The operating date, echoed in <c>yyyy-MM-dd</c> form.</summary>
    public required string Date { get; init; }

    /// <summary>The unified status name (see <see cref="FlightStatusCode"/>).</summary>
    public required string Status { get; init; }

    /// <summary>The provider whose data was selected, or <c>null</c> when unknown.</summary>
    public string? Source { get; init; }

    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }
    public DateTimeOffset? ActualDepartureUtc { get; init; }
    public DateTimeOffset? ActualArrivalUtc { get; init; }

    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }

    public DateTimeOffset? LastUpdatedUtc { get; init; }

    /// <summary>Human-readable explanation, populated when status is <c>Unknown</c>.</summary>
    public string? Message { get; init; }

    /// <summary>Builds an <c>Unknown</c> result with an explanatory message.</summary>
    public static FlightStatusResult Unknown(string flightNumber, string date, string message) => new()
    {
        FlightNumber = flightNumber,
        Date = date,
        Status = FlightStatusCode.Unknown.ToString(),
        Source = null,
        Message = message
    };
}
