using FlightStatus.Api.Endpoints;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>Covers the query-string validation rules for the endpoint. See <c>spec.md</c> §6.</summary>
public class FlightStatusRequestValidatorTests
{
    [Fact]
    public void Valid_request_parses_the_date()
    {
        var ok = FlightStatusRequestValidator.TryValidate("SK100", "2026-06-11", out var date, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Equal(new DateOnly(2026, 6, 11), date);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_flight_number_is_rejected(string? flightNumber)
    {
        var ok = FlightStatusRequestValidator.TryValidate(flightNumber, "2026-06-11", out _, out var errors);

        Assert.False(ok);
        Assert.Contains("flightNumber", errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_date_is_rejected(string? date)
    {
        var ok = FlightStatusRequestValidator.TryValidate("SK100", date, out _, out var errors);

        Assert.False(ok);
        Assert.Contains("date", errors.Keys);
    }

    [Theory]
    [InlineData("11-06-2026")]   // wrong order
    [InlineData("2026/06/11")]   // wrong separator
    [InlineData("2026-13-01")]   // invalid month
    [InlineData("not-a-date")]
    public void Invalid_date_format_is_rejected(string date)
    {
        var ok = FlightStatusRequestValidator.TryValidate("SK100", date, out _, out var errors);

        Assert.False(ok);
        Assert.Contains("date", errors.Keys);
    }

    [Fact]
    public void Both_fields_missing_reports_both_errors()
    {
        var ok = FlightStatusRequestValidator.TryValidate(null, null, out _, out var errors);

        Assert.False(ok);
        Assert.Contains("flightNumber", errors.Keys);
        Assert.Contains("date", errors.Keys);
    }
}
