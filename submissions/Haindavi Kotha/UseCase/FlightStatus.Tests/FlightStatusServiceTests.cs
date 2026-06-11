using FlightStatus.Api.Models;
using FlightStatus.Api.Normalization;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Services;
using FlightStatus.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>
/// Covers provider selection (later <c>lastUpdatedUtc</c> wins), single-provider and
/// no-provider paths, and graceful handling of provider failures. See <c>spec.md</c> §5.
/// </summary>
public class FlightStatusServiceTests
{
    private static readonly DateOnly Date = new(2026, 6, 11);

    private static DateTimeOffset At(int hour, int minute) =>
        new(2026, 6, 11, hour, minute, 0, TimeSpan.Zero);

    private static FlightStatusService BuildService(params IFlightStatusProvider[] providers) =>
        new(providers, new FlightStatusNormalizer(), NullLogger<FlightStatusService>.Instance);

    private static RawProviderResponse Resp(
        string provider, string nativeStatus, DateTimeOffset updated,
        string? gate = null) => new()
    {
        ProviderName = provider,
        FlightNumber = "SK100",
        NativeStatus = nativeStatus,
        ScheduledDepartureUtc = At(12, 0),
        ScheduledArrivalUtc = At(14, 0),
        Gate = gate,
        LastUpdatedUtc = updated
    };

    [Fact]
    public async Task Prefers_the_provider_with_the_later_last_updated_timestamp()
    {
        var older = new FakeProvider("AeroTrack", Resp("AeroTrack", "ACTIVE", At(10, 0), gate: "A3"));
        var newer = new FakeProvider("QuickFlight", Resp("QuickFlight", "ON_SCHEDULE", At(10, 5)));

        var result = await BuildService(older, newer).GetStatusAsync("SK100", Date, default);

        Assert.Equal("QuickFlight", result.Source);
        Assert.Equal(nameof(FlightStatusCode.OnTime), result.Status);
        Assert.Null(result.Gate); // QuickFlight carries no gate
    }

    [Fact]
    public async Task Uses_the_only_responding_provider()
    {
        var responding = new FakeProvider("QuickFlight", Resp("QuickFlight", "ON_SCHEDULE", At(11, 0)));
        var silent = new FakeProvider("AeroTrack", response: null);

        var result = await BuildService(responding, silent).GetStatusAsync("SK500", Date, default);

        Assert.Equal("QuickFlight", result.Source);
        Assert.Equal(nameof(FlightStatusCode.OnTime), result.Status);
    }

    [Fact]
    public async Task Returns_Unknown_with_message_when_no_provider_responds()
    {
        var a = new FakeProvider("AeroTrack", response: null);
        var b = new FakeProvider("QuickFlight", response: null);

        var result = await BuildService(a, b).GetStatusAsync("SK999", Date, default);

        Assert.Equal(nameof(FlightStatusCode.Unknown), result.Status);
        Assert.Null(result.Source);
        Assert.Contains("SK999", result.Message);
        Assert.Equal("2026-06-11", result.Date);
    }

    [Fact]
    public async Task A_failing_provider_does_not_fail_the_request()
    {
        var failing = new FakeProvider("AeroTrack", throwOnCall: new TimeoutException("boom"));
        var healthy = new FakeProvider("QuickFlight", Resp("QuickFlight", "LATE", At(9, 30)));

        var result = await BuildService(failing, healthy).GetStatusAsync("SK200", Date, default);

        Assert.Equal("QuickFlight", result.Source);
        Assert.Equal(nameof(FlightStatusCode.Delayed), result.Status);
        Assert.Equal(1, failing.CallCount);
    }

    [Fact]
    public async Task Returns_Unknown_when_all_providers_fail()
    {
        var a = new FakeProvider("AeroTrack", throwOnCall: new InvalidOperationException());
        var b = new FakeProvider("QuickFlight", throwOnCall: new TimeoutException());

        var result = await BuildService(a, b).GetStatusAsync("SK100", Date, default);

        Assert.Equal(nameof(FlightStatusCode.Unknown), result.Status);
        Assert.Null(result.Source);
    }

    [Fact]
    public async Task Projects_full_AeroTrack_detail_onto_the_result()
    {
        var aeroTrack = new RawProviderResponse
        {
            ProviderName = "AeroTrack",
            FlightNumber = "SK200",
            NativeStatus = "DELAYED",
            ScheduledDepartureUtc = At(9, 0),
            ActualDepartureUtc = At(9, 45),
            ScheduledArrivalUtc = At(11, 0),
            Terminal = "2",
            Gate = "B14",
            DelayReason = "Late inbound aircraft",
            LastUpdatedUtc = At(9, 50)
        };

        var result = await BuildService(new FakeProvider("AeroTrack", aeroTrack))
            .GetStatusAsync("SK200", Date, default);

        Assert.Equal(nameof(FlightStatusCode.Delayed), result.Status);
        Assert.Equal("2", result.Terminal);
        Assert.Equal("B14", result.Gate);
        Assert.Equal("Late inbound aircraft", result.DelayReason);
        Assert.Equal(At(9, 45), result.ActualDepartureUtc);
    }
}
