using FlightStatus.Api.Models;

namespace FlightStatus.Api.Services;

/// <summary>
/// Orchestrates the providers and produces a single unified <see cref="FlightStatusResult"/>.
/// </summary>
public interface IFlightStatusService
{
    /// <summary>
    /// Queries all registered providers, selects the freshest usable response,
    /// normalises it and returns the unified result. Never throws for provider
    /// failures; returns an <c>Unknown</c> result when nothing usable is available.
    /// </summary>
    Task<FlightStatusResult> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken);
}
