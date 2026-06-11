using FlightStatus.Api.Models;
using FlightStatus.Api.Normalization;
using FlightStatus.Api.Providers;

namespace FlightStatus.Api.Services;

/// <summary>
/// Default <see cref="IFlightStatusService"/>. Fans out to every registered
/// <see cref="IFlightStatusProvider"/>, isolates and logs individual provider failures,
/// selects the response with the latest <c>LastUpdatedUtc</c>, normalises it and projects
/// it onto a <see cref="FlightStatusResult"/>. See <c>spec.md</c> §5.
/// </summary>
public sealed class FlightStatusService : IFlightStatusService
{
    private readonly IReadOnlyList<IFlightStatusProvider> _providers;
    private readonly IFlightStatusNormalizer _normalizer;
    private readonly ILogger<FlightStatusService> _logger;

    public FlightStatusService(
        IEnumerable<IFlightStatusProvider> providers,
        IFlightStatusNormalizer normalizer,
        ILogger<FlightStatusService> logger)
    {
        _providers = providers?.ToList() ?? throw new ArgumentNullException(nameof(providers));
        _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<FlightStatusResult> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken)
    {
        var dateText = date.ToString("yyyy-MM-dd");
        _logger.LogInformation(
            "Querying {ProviderCount} providers for flight {FlightNumber} on {Date}.",
            _providers.Count, flightNumber, dateText);

        var responses = await QueryAllProvidersAsync(flightNumber, date, cancellationToken);

        if (responses.Count == 0)
        {
            _logger.LogWarning(
                "No usable response for flight {FlightNumber} on {Date}; returning Unknown.",
                flightNumber, dateText);

            return FlightStatusResult.Unknown(
                flightNumber, dateText,
                $"No status available from any provider for flight {flightNumber} on {dateText}.");
        }

        // Provider selection: prefer the latest update. Ties resolve to the first
        // registered provider via stable ordering.
        var winner = responses
            .OrderByDescending(r => r.LastUpdatedUtc)
            .First();

        _logger.LogInformation(
            "Selected provider {Provider} (updated {LastUpdatedUtc:o}) for flight {FlightNumber}.",
            winner.ProviderName, winner.LastUpdatedUtc, flightNumber);

        var status = _normalizer.Normalize(winner);
        return Project(winner, status, dateText);
    }

    /// <summary>
    /// Calls every provider, returning only usable (non-null) responses. Any provider
    /// that throws is logged and skipped so one failing provider cannot fail the request.
    /// </summary>
    private async Task<List<RawProviderResponse>> QueryAllProvidersAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken)
    {
        var tasks = _providers.Select(p => QuerySafelyAsync(p, flightNumber, date, cancellationToken));
        var results = await Task.WhenAll(tasks);
        return results.Where(r => r is not null).Cast<RawProviderResponse>().ToList();
    }

    private async Task<RawProviderResponse?> QuerySafelyAsync(
        IFlightStatusProvider provider, string flightNumber, DateOnly date, CancellationToken cancellationToken)
    {
        try
        {
            var response = await provider.GetFlightStatusAsync(flightNumber, date, cancellationToken);
            if (response is null)
            {
                _logger.LogInformation(
                    "Provider {Provider} returned no data for flight {FlightNumber}.",
                    provider.Name, flightNumber);
            }

            return response;
        }
        catch (Exception ex)
        {
            // Graceful degradation: treat a failing provider as "no response".
            _logger.LogError(ex,
                "Provider {Provider} failed for flight {FlightNumber}; treating as no response.",
                provider.Name, flightNumber);
            return null;
        }
    }

    private static FlightStatusResult Project(
        RawProviderResponse source, FlightStatusCode status, string dateText) => new()
    {
        FlightNumber = source.FlightNumber,
        Date = dateText,
        Status = status.ToString(),
        Source = source.ProviderName,
        ScheduledDepartureUtc = source.ScheduledDepartureUtc,
        ScheduledArrivalUtc = source.ScheduledArrivalUtc,
        ActualDepartureUtc = source.ActualDepartureUtc,
        ActualArrivalUtc = source.ActualArrivalUtc,
        Terminal = source.Terminal,
        Gate = source.Gate,
        DelayReason = source.DelayReason,
        LastUpdatedUtc = source.LastUpdatedUtc,
        Message = status == FlightStatusCode.Unknown
            ? "Provider returned a status that could not be recognised."
            : null
    };
}
