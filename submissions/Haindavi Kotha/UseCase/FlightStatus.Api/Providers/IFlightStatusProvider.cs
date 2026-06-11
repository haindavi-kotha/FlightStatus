using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Abstraction over a flight-data provider. Concrete implementations are registered
/// in DI and consumed as <see cref="IEnumerable{T}"/> — the endpoint and aggregation
/// service depend only on this interface, never on a concrete provider type.
/// </summary>
public interface IFlightStatusProvider
{
    /// <summary>A stable, human-readable provider name (used for logging and selection).</summary>
    string Name { get; }

    /// <summary>
    /// Returns the provider's raw status for the flight/date, or <c>null</c> when the
    /// provider has no usable data (unknown flight or a handled failure).
    /// </summary>
    Task<RawProviderResponse?> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken);
}
