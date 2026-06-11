using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Deterministic stub of the verbose "AeroTrack" provider. Returns full status detail
/// (scheduled and actual times, terminal, gate, delay reason) using its own status
/// vocabulary. Data is hardcoded by flight number; unknown flights yield <c>null</c>.
/// No network calls are made. See <c>spec.md</c> §7 for the data set.
/// </summary>
public sealed class AeroTrackProvider : IFlightStatusProvider
{
    public string Name => "AeroTrack";

    private static readonly IReadOnlyDictionary<string, RawProviderResponse> Data =
        new Dictionary<string, RawProviderResponse>(StringComparer.OrdinalIgnoreCase)
        {
            ["SK100"] = new RawProviderResponse
            {
                ProviderName = "AeroTrack",
                FlightNumber = "SK100",
                NativeStatus = "ACTIVE",
                ScheduledDepartureUtc = Utc(12, 00),
                ScheduledArrivalUtc = Utc(14, 00),
                ActualDepartureUtc = Utc(12, 05), // +5 min => within 15 => OnTime
                Terminal = "1",
                Gate = "A3",
                LastUpdatedUtc = Utc(10, 00) // older than QuickFlight (10:05)
            },
            ["SK200"] = new RawProviderResponse
            {
                ProviderName = "AeroTrack",
                FlightNumber = "SK200",
                NativeStatus = "DELAYED",
                ScheduledDepartureUtc = Utc(09, 00),
                ScheduledArrivalUtc = Utc(11, 00),
                ActualDepartureUtc = Utc(09, 45), // +45 min => Delayed
                Terminal = "2",
                Gate = "B14",
                DelayReason = "Late inbound aircraft",
                LastUpdatedUtc = Utc(09, 50) // newer than QuickFlight (09:30)
            },
            ["SK300"] = new RawProviderResponse
            {
                ProviderName = "AeroTrack",
                FlightNumber = "SK300",
                NativeStatus = "CANCELLED",
                ScheduledDepartureUtc = Utc(07, 30),
                ScheduledArrivalUtc = Utc(09, 30),
                Terminal = "3",
                LastUpdatedUtc = Utc(08, 00)
            },
            ["SK400"] = new RawProviderResponse
            {
                ProviderName = "AeroTrack",
                FlightNumber = "SK400",
                NativeStatus = "DIVERTED",
                ScheduledDepartureUtc = Utc(11, 00),
                ScheduledArrivalUtc = Utc(13, 00),
                ActualDepartureUtc = Utc(11, 10),
                ActualArrivalUtc = Utc(13, 40),
                DivertedToAirport = "LHR",
                LastUpdatedUtc = Utc(13, 15)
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
