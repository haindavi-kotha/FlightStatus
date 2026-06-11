using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FlightStatus.Tests;

/// <summary>
/// End-to-end tests over the real DI graph and stub data set, exercising the HTTP
/// contract: status codes, validation problems and the unified result shape.
/// </summary>
public class FlightStatusEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FlightStatusEndpointTests(WebApplicationFactory<Program> factory) =>
        _client = factory.CreateClient();

    [Fact]
    public async Task Both_providers_respond_later_QuickFlight_wins_OnTime()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SK100&date=2026-06-11");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("OnTime", json.GetProperty("status").GetString());
        Assert.Equal("QuickFlight", json.GetProperty("source").GetString());
    }

    [Fact]
    public async Task AeroTrack_delayed_exposes_full_detail()
    {
        var json = await _client.GetFromJsonAsync<JsonElement>(
            "/flights/status?flightNumber=SK200&date=2026-06-11");

        Assert.Equal("Delayed", json.GetProperty("status").GetString());
        Assert.Equal("AeroTrack", json.GetProperty("source").GetString());
        Assert.Equal("B14", json.GetProperty("gate").GetString());
        Assert.Equal("Late inbound aircraft", json.GetProperty("delayReason").GetString());
    }

    [Theory]
    [InlineData("SK300", "Cancelled")]
    [InlineData("SK400", "Diverted")]
    [InlineData("SK500", "OnTime")]
    public async Task Single_provider_paths_resolve_correctly(string flight, string expectedStatus)
    {
        var json = await _client.GetFromJsonAsync<JsonElement>(
            $"/flights/status?flightNumber={flight}&date=2026-06-11");

        Assert.Equal(expectedStatus, json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_flight_returns_200_with_Unknown_status()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SK999&date=2026-06-11");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unknown", json.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("message").GetString()));
    }

    [Fact]
    public async Task Missing_flight_number_returns_400()
    {
        var response = await _client.GetAsync("/flights/status?date=2026-06-11");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Missing_date_returns_400()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SK100");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_date_returns_400()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SK100&date=11-06-2026");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
