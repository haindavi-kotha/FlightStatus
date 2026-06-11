using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;

namespace FlightStatus.Tests.Fakes;

/// <summary>
/// Configurable in-memory provider used to drive <c>FlightStatusService</c> tests:
/// it can return a fixed response, return <c>null</c>, or throw to simulate failure.
/// </summary>
public sealed class FakeProvider : IFlightStatusProvider
{
    private readonly RawProviderResponse? _response;
    private readonly Exception? _throw;

    public FakeProvider(string name, RawProviderResponse? response = null, Exception? throwOnCall = null)
    {
        Name = name;
        _response = response;
        _throw = throwOnCall;
    }

    public string Name { get; }

    public int CallCount { get; private set; }

    public Task<RawProviderResponse?> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken)
    {
        CallCount++;
        if (_throw is not null)
        {
            throw _throw;
        }

        return Task.FromResult(_response);
    }
}
