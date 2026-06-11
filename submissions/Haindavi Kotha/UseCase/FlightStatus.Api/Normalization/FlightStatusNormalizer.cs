using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;

namespace FlightStatus.Api.Normalization;

/// <summary>
/// The normalisation layer. Owns the vocabulary maps for <b>both</b> providers and the
/// shared 15-minute timing rule, keeping every normalisation decision in one
/// side-effect-free, unit-testable place. See <c>spec.md</c> §3.
/// </summary>
public sealed class FlightStatusNormalizer : IFlightStatusNormalizer
{
    /// <summary>The schedule tolerance: actuals within this window are still OnTime.</summary>
    public static readonly TimeSpan OnTimeThreshold = TimeSpan.FromMinutes(15);

    /// <inheritdoc />
    public FlightStatusCode Normalize(RawProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var native = (response.NativeStatus ?? string.Empty).Trim();

        return response.ProviderName switch
        {
            "AeroTrack" => NormalizeAeroTrack(native, response),
            "QuickFlight" => NormalizeQuickFlight(native),
            _ => FlightStatusCode.Unknown
        };
    }

    /// <summary>AeroTrack uses a verbose vocabulary and may carry actual times.</summary>
    private static FlightStatusCode NormalizeAeroTrack(string native, RawProviderResponse r) =>
        native.ToUpperInvariant() switch
        {
            "CANCELLED" => FlightStatusCode.Cancelled,
            "DIVERTED" => FlightStatusCode.Diverted,
            "DELAYED" => FlightStatusCode.Delayed,
            "SCHEDULED" or "ACTIVE" or "LANDED" => ApplyTimingRule(r),
            _ => FlightStatusCode.Unknown
        };

    /// <summary>QuickFlight is minimal: its native status is trusted directly.</summary>
    private static FlightStatusCode NormalizeQuickFlight(string native) =>
        native.ToUpperInvariant() switch
        {
            "ON_SCHEDULE" => FlightStatusCode.OnTime,
            "LATE" => FlightStatusCode.Delayed,
            "CANCELLED" => FlightStatusCode.Cancelled,
            "DIVERTED" => FlightStatusCode.Diverted,
            _ => FlightStatusCode.Unknown
        };

    /// <summary>
    /// The 15-minute rule: a flight is <see cref="FlightStatusCode.Delayed"/> when either
    /// the actual departure or the actual arrival is more than 15 minutes after schedule.
    /// With no actual times yet, the flight is treated as <see cref="FlightStatusCode.OnTime"/>.
    /// </summary>
    private static FlightStatusCode ApplyTimingRule(RawProviderResponse r)
    {
        if (IsBeyondThreshold(r.ScheduledDepartureUtc, r.ActualDepartureUtc) ||
            IsBeyondThreshold(r.ScheduledArrivalUtc, r.ActualArrivalUtc))
        {
            return FlightStatusCode.Delayed;
        }

        return FlightStatusCode.OnTime;
    }

    private static bool IsBeyondThreshold(DateTimeOffset? scheduled, DateTimeOffset? actual)
    {
        if (scheduled is null || actual is null)
        {
            return false;
        }

        return actual.Value - scheduled.Value > OnTimeThreshold;
    }
}
