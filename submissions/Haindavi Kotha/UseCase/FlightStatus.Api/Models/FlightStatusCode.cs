namespace FlightStatus.Api.Models;

/// <summary>
/// The single, provider-agnostic flight status vocabulary that both provider
/// vocabularies are normalised onto. See <c>spec.md</c> §2.
/// </summary>
public enum FlightStatusCode
{
    /// <summary>Departing/arrived within 15 minutes of schedule.</summary>
    OnTime,

    /// <summary>Departure or arrival pushed beyond 15 minutes.</summary>
    Delayed,

    /// <summary>Flight will not operate.</summary>
    Cancelled,

    /// <summary>Flight landed at a different airport.</summary>
    Diverted,

    /// <summary>Provider returned no usable status.</summary>
    Unknown
}
