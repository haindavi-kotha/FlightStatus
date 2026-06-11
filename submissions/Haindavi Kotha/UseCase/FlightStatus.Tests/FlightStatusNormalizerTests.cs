using FlightStatus.Api.Models;
using FlightStatus.Api.Normalization;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>
/// Covers the normalisation rules for both provider vocabularies and the 15-minute
/// timing rule (including the boundary case). See <c>spec.md</c> §3.
/// </summary>
public class FlightStatusNormalizerTests
{
    private readonly FlightStatusNormalizer _sut = new();

    private static DateTimeOffset At(int hour, int minute) =>
        new(2026, 6, 11, hour, minute, 0, TimeSpan.Zero);

    private static RawProviderResponse Response(
        string provider, string nativeStatus,
        DateTimeOffset? schedDep = null, DateTimeOffset? actualDep = null,
        DateTimeOffset? schedArr = null, DateTimeOffset? actualArr = null) => new()
    {
        ProviderName = provider,
        FlightNumber = "SK100",
        NativeStatus = nativeStatus,
        ScheduledDepartureUtc = schedDep,
        ActualDepartureUtc = actualDep,
        ScheduledArrivalUtc = schedArr,
        ActualArrivalUtc = actualArr,
        LastUpdatedUtc = At(10, 0)
    };

    // ---- AeroTrack vocabulary ----

    [Theory]
    [InlineData("CANCELLED", FlightStatusCode.Cancelled)]
    [InlineData("DIVERTED", FlightStatusCode.Diverted)]
    [InlineData("DELAYED", FlightStatusCode.Delayed)]
    [InlineData("cancelled", FlightStatusCode.Cancelled)] // case-insensitive
    [InlineData("WURBLE", FlightStatusCode.Unknown)]       // unrecognised
    [InlineData("", FlightStatusCode.Unknown)]
    public void AeroTrack_terminal_vocabulary_maps_directly(string native, FlightStatusCode expected)
    {
        var result = _sut.Normalize(Response("AeroTrack", native));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AeroTrack_active_within_15_minutes_is_OnTime()
    {
        var r = Response("AeroTrack", "ACTIVE", schedDep: At(12, 0), actualDep: At(12, 5));
        Assert.Equal(FlightStatusCode.OnTime, _sut.Normalize(r));
    }

    [Fact]
    public void AeroTrack_exactly_15_minutes_late_is_still_OnTime()
    {
        var r = Response("AeroTrack", "ACTIVE", schedDep: At(12, 0), actualDep: At(12, 15));
        Assert.Equal(FlightStatusCode.OnTime, _sut.Normalize(r));
    }

    [Fact]
    public void AeroTrack_departure_more_than_15_minutes_late_is_Delayed()
    {
        var r = Response("AeroTrack", "ACTIVE", schedDep: At(12, 0), actualDep: At(12, 16));
        Assert.Equal(FlightStatusCode.Delayed, _sut.Normalize(r));
    }

    [Fact]
    public void AeroTrack_arrival_delay_alone_makes_flight_Delayed()
    {
        var r = Response("AeroTrack", "LANDED",
            schedDep: At(12, 0), actualDep: At(12, 5),
            schedArr: At(14, 0), actualArr: At(14, 45));
        Assert.Equal(FlightStatusCode.Delayed, _sut.Normalize(r));
    }

    [Fact]
    public void AeroTrack_scheduled_without_actuals_is_OnTime()
    {
        var r = Response("AeroTrack", "SCHEDULED", schedDep: At(12, 0));
        Assert.Equal(FlightStatusCode.OnTime, _sut.Normalize(r));
    }

    // ---- QuickFlight vocabulary ----

    [Theory]
    [InlineData("ON_SCHEDULE", FlightStatusCode.OnTime)]
    [InlineData("LATE", FlightStatusCode.Delayed)]
    [InlineData("CANCELLED", FlightStatusCode.Cancelled)]
    [InlineData("DIVERTED", FlightStatusCode.Diverted)]
    [InlineData("on_schedule", FlightStatusCode.OnTime)] // case-insensitive
    [InlineData("???", FlightStatusCode.Unknown)]
    public void QuickFlight_vocabulary_maps_directly(string native, FlightStatusCode expected)
    {
        var result = _sut.Normalize(Response("QuickFlight", native));
        Assert.Equal(expected, result);
    }

    // ---- Cross-cutting ----

    [Fact]
    public void Unknown_provider_name_maps_to_Unknown()
    {
        var r = Response("MysteryProvider", "ON_SCHEDULE");
        Assert.Equal(FlightStatusCode.Unknown, _sut.Normalize(r));
    }

    [Fact]
    public void Null_response_throws()
    {
        Assert.Throws<ArgumentNullException>(() => _sut.Normalize(null!));
    }
}
