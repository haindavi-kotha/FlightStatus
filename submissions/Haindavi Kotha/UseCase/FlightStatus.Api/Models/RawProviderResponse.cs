namespace FlightStatus.Api.Models;

/// <summary>
/// A provider's response in its own shape, before normalisation. Each concrete
/// provider populates the fields it supports; unsupported fields stay <c>null</c>.
/// A provider returns <c>null</c> (not an empty instance) to signal "no usable
/// response" — e.g. an unknown flight or a transient failure. See <c>spec.md</c> §4.
/// </summary>
public sealed record RawProviderResponse
{
    /// <summary>Name of the provider that produced this response.</summary>
    public required string ProviderName { get; init; }

    /// <summary>The flight number the response relates to.</summary>
    public required string FlightNumber { get; init; }

    /// <summary>The provider's native status text (its own vocabulary).</summary>
    public required string NativeStatus { get; init; }

    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }
    public DateTimeOffset? ActualDepartureUtc { get; init; }
    public DateTimeOffset? ActualArrivalUtc { get; init; }

    /// <summary>Terminal (AeroTrack only).</summary>
    public string? Terminal { get; init; }

    /// <summary>Gate (AeroTrack only).</summary>
    public string? Gate { get; init; }

    /// <summary>Delay reason (AeroTrack only, when delayed).</summary>
    public string? DelayReason { get; init; }

    /// <summary>Destination airport the flight was diverted to (AeroTrack only).</summary>
    public string? DivertedToAirport { get; init; }

    /// <summary>When the provider last refreshed this data. Drives provider selection.</summary>
    public required DateTimeOffset LastUpdatedUtc { get; init; }
}
