using System.Globalization;

namespace FlightStatus.Api.Endpoints;

/// <summary>
/// Validates the raw query-string inputs for the flight status endpoint.
/// Kept separate from the endpoint so the rules are independently unit-testable.
/// </summary>
public static class FlightStatusRequestValidator
{
    /// <summary>
    /// Validates <paramref name="flightNumber"/> and <paramref name="date"/>.
    /// </summary>
    /// <param name="flightNumber">Raw flight number from the query string.</param>
    /// <param name="date">Raw date string from the query string.</param>
    /// <param name="parsedDate">The parsed date when validation succeeds.</param>
    /// <param name="errors">Field-keyed validation errors when it fails.</param>
    /// <returns><c>true</c> when the request is valid.</returns>
    public static bool TryValidate(
        string? flightNumber,
        string? date,
        out DateOnly parsedDate,
        out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();
        parsedDate = default;

        if (string.IsNullOrWhiteSpace(flightNumber))
        {
            errors["flightNumber"] = ["flightNumber is required."];
        }

        if (string.IsNullOrWhiteSpace(date))
        {
            errors["date"] = ["date is required."];
        }
        else if (!DateOnly.TryParseExact(
                     date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                     DateTimeStyles.None, out parsedDate))
        {
            errors["date"] = ["date must be a valid calendar date in yyyy-MM-dd format."];
        }

        return errors.Count == 0;
    }
}
