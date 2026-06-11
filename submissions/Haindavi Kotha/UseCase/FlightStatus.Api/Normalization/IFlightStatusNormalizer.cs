using FlightStatus.Api.Models;

namespace FlightStatus.Api.Normalization;

/// <summary>
/// Maps a single provider's <see cref="RawProviderResponse"/> (in its native vocabulary)
/// onto the unified <see cref="FlightStatusCode"/>.
/// </summary>
public interface IFlightStatusNormalizer
{
    /// <summary>Normalises one provider response to the unified status enum.</summary>
    FlightStatusCode Normalize(RawProviderResponse response);
}
