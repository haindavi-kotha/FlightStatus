using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Deterministic stub of the minimal "QuickFlight" provider. Returns only status and
/// scheduled times using its own status vocabulary — no gate, terminal or delay reason.
/// Data is hardcoded by flight number; unknown flights yield <c>null</c>. No network
/// calls are made. See <c>spec.md</c> §7 for the data set.
/// </summary>
public sealed class QuickFlightProvider : IFlightStatusProvider
{
    public string Name => "QuickFlight";

    private static readonly IReadOnlyDictionary<string, RawProviderResponse> Data =
        new Dictionary<string, RawProviderResponse>(StringComparer.OrdinalIgnoreCase)
        {
            ["SK100"] = new RawProviderResponse
            {
                ProviderName = "QuickFlight",
                FlightNumber = "SK100",
                NativeStatus = "ON_SCHEDULE",
                ScheduledDepartureUtc = Utc(12, 00),
                ScheduledArrivalUtc = Utc(14, 00),
                LastUpdatedUtc = Utc(10, 05) // newer than AeroTrack (10:00) => wins
            },
            ["SK200"] = new RawProviderResponse
            {
                ProviderName = "QuickFlight",
                FlightNumber = "SK200",
                NativeStatus = "LATE",
                ScheduledDepartureUtc = Utc(09, 00),
                ScheduledArrivalUtc = Utc(11, 00),
                LastUpdatedUtc = Utc(09, 30) // older than AeroTrack (09:50)
            },
            ["SK500"] = new RawProviderResponse
            {
                ProviderName = "QuickFlight",
                FlightNumber = "SK500",
                NativeStatus = "ON_SCHEDULE",
                ScheduledDepartureUtc = Utc(15, 00),
                ScheduledArrivalUtc = Utc(17, 30),
                LastUpdatedUtc = Utc(11, 00)
            }
        };

    /// <inheritdoc />
    public Task<RawProviderResponse?> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken)
    {
        Data.TryGetValue(flightNumber, out var response);
        return Task.FromResult(response);
    }

    private static DateTimeOffset Utc(int hour, int minute) =>
        new(2026, 6, 11, hour, minute, 0, TimeSpan.Zero);
}
