# Flight Status — Specification (written first)

> This document is authored **before** any implementation file. It defines the data
> model, the provider abstraction, the normalisation rules and the public API contract.
> Implementation follows this contract exactly.

---

## 1. Assumptions

These assumptions were made explicit before coding. They are revisited in `reflection.md`.

1. **Deterministic stubs.** Both providers are stubbed with a small, hardcoded set of
   responses keyed by flight number. No real APIs, no network, no secrets.
2. **Date semantics.** `date` is the local operating date of the flight in `yyyy-MM-dd`
   format. The stubs ignore the date for data selection but it is validated and echoed
   back so the contract is correct. (Documented limitation.)
3. **All timestamps are UTC.** Provider responses expose `lastUpdatedUtc` and all
   scheduled/actual times in UTC (`DateTimeOffset`). The 15‑minute rule is evaluated in UTC.
4. **"15 minutes" rule.** A flight is `Delayed` when **either** the actual departure
   **or** the actual arrival is more than 15 minutes after the scheduled time. Exactly
   15 minutes (`<= 15`) is still `OnTime`.
5. **Provider selection.** When both providers return a usable result, the one with the
   **later `lastUpdatedUtc`** wins. Ties (identical timestamps) resolve to the first
   registered provider deterministically.
6. **Provider failure ≠ application failure.** A provider that throws or times out is
   treated as "no response" and logged. The other provider's result is still used.
7. **No data from either provider** (no response, both failed, or unknown flight) →
   HTTP 200 with `status = "Unknown"` and a human‑readable `message`. This is a valid
   business outcome, not an error.
8. **Validation errors** (missing/blank `flightNumber` or missing/invalid `date`) →
   HTTP 400 with a problem description. These are client errors.
9. **Status precedence.** `Cancelled` and `Diverted` are terminal facts and take
   precedence over timing. If a provider reports the flight cancelled/diverted, the
   15‑minute timing rule is **not** applied.

---

## 2. Unified status enum

```text
OnTime     Departing/arrived within 15 minutes of schedule
Delayed    Departure or arrival pushed beyond 15 minutes
Cancelled  Flight will not operate
Diverted   Flight landed at a different airport
Unknown    Provider returned no usable status
```

```csharp
public enum FlightStatusCode
{
    OnTime,
    Delayed,
    Cancelled,
    Diverted,
    Unknown
}
```

---

## 3. Provider vocabularies (native → unified)

The two providers use **different status vocabularies**. The normalisation layer owns the
mapping for both.

### AeroTrack (verbose, full detail)

| Native status | Maps to                                            |
| ------------- | -------------------------------------------------- |
| `SCHEDULED`   | timing rule (no actuals yet ⇒ `OnTime`)            |
| `ACTIVE`      | timing rule on actual departure                    |
| `LANDED`      | timing rule on actual departure **and** arrival    |
| `DELAYED`     | `Delayed`                                          |
| `CANCELLED`   | `Cancelled`                                        |
| `DIVERTED`    | `Diverted`                                         |
| *(anything else / empty)* | `Unknown`                              |

### QuickFlight (minimal: status + scheduled times only)

| Native status  | Maps to     |
| -------------- | ----------- |
| `ON_SCHEDULE`  | `OnTime`    |
| `LATE`         | `Delayed`   |
| `CANCELLED`    | `Cancelled` |
| `DIVERTED`     | `Diverted`  |
| *(anything else / empty)* | `Unknown` |

QuickFlight never carries actual times, gate, terminal or delay reason, so the timing
rule cannot refine its result — its native status is trusted directly.

---

## 4. Internal data model

### `RawProviderResponse` — what a provider returns

```csharp
public sealed record RawProviderResponse
{
    public required string ProviderName { get; init; }      // "AeroTrack" | "QuickFlight"
    public required string FlightNumber { get; init; }
    public required string NativeStatus { get; init; }      // provider's own vocabulary
    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }
    public DateTimeOffset? ActualDepartureUtc { get; init; }
    public DateTimeOffset? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }                  // AeroTrack only
    public string? Gate { get; init; }                      // AeroTrack only
    public string? DelayReason { get; init; }               // AeroTrack only, when delayed
    public string? DivertedToAirport { get; init; }         // AeroTrack only, when diverted
    public required DateTimeOffset LastUpdatedUtc { get; init; }
}
```

A provider returns `null` to mean **"no usable response"** (unknown flight or failure).

### `FlightStatusResult` — the API response

```csharp
public sealed record FlightStatusResult
{
    public required string FlightNumber { get; init; }
    public required string Date { get; init; }              // echoed yyyy-MM-dd
    public required string Status { get; init; }            // FlightStatusCode name
    public string? Source { get; init; }                    // winning provider name
    public DateTimeOffset? ScheduledDepartureUtc { get; init; }
    public DateTimeOffset? ScheduledArrivalUtc { get; init; }
    public DateTimeOffset? ActualDepartureUtc { get; init; }
    public DateTimeOffset? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public DateTimeOffset? LastUpdatedUtc { get; init; }
    public string? Message { get; init; }                   // populated for Unknown
}
```

Optional fields are `null` when the winning provider does not supply them (e.g. a
QuickFlight result has no gate/terminal/delay reason). The frontend hides absent fields.

---

## 5. Interfaces

### Provider abstraction

```csharp
public interface IFlightStatusProvider
{
    string Name { get; }
    Task<RawProviderResponse?> GetFlightStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken);
}
```

Two concrete stubs implement it: `AeroTrackProvider`, `QuickFlightProvider`.
They are registered in DI and injected as `IEnumerable<IFlightStatusProvider>`.
**The endpoint references only the interface, never a concrete type.**

### Normalisation layer

```csharp
public interface IFlightStatusNormalizer
{
    FlightStatusCode Normalize(RawProviderResponse response);
}
```

Owns both vocabulary maps and the 15‑minute timing rule. Pure and side‑effect free →
directly unit‑testable.

### Aggregation service

```csharp
public interface IFlightStatusService
{
    Task<FlightStatusResult> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken);
}
```

Responsibilities: fan out to all providers, swallow + log individual provider failures,
select the response with the later `lastUpdatedUtc`, normalise it, and project it onto
`FlightStatusResult`. Returns an `Unknown` result with a message when nothing usable
is available.

---

## 6. HTTP contract

```
GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}
```

| Condition                                   | HTTP | Body                                          |
| ------------------------------------------- | ---- | --------------------------------------------- |
| Valid request                               | 200  | `FlightStatusResult`                          |
| Missing/blank `flightNumber`                | 400  | `ProblemDetails` (validation)                 |
| Missing/invalid `date` (not `yyyy-MM-dd`)   | 400  | `ProblemDetails` (validation)                 |
| Neither provider returns usable data        | 200  | `FlightStatusResult` with `status = Unknown`  |

### Example — both respond, later one wins (QuickFlight)

`GET /flights/status?flightNumber=SK100&date=2026-06-11`

```json
{
  "flightNumber": "SK100",
  "date": "2026-06-11",
  "status": "OnTime",
  "source": "QuickFlight",
  "scheduledDepartureUtc": "2026-06-11T12:00:00+00:00",
  "scheduledArrivalUtc": "2026-06-11T14:00:00+00:00",
  "actualDepartureUtc": null,
  "actualArrivalUtc": null,
  "terminal": null,
  "gate": null,
  "delayReason": null,
  "lastUpdatedUtc": "2026-06-11T10:05:00+00:00",
  "message": null
}
```

### Example — AeroTrack delayed with full detail

`GET /flights/status?flightNumber=SK200&date=2026-06-11`

```json
{
  "flightNumber": "SK200",
  "date": "2026-06-11",
  "status": "Delayed",
  "source": "AeroTrack",
  "scheduledDepartureUtc": "2026-06-11T09:00:00+00:00",
  "scheduledArrivalUtc": "2026-06-11T11:00:00+00:00",
  "actualDepartureUtc": "2026-06-11T09:45:00+00:00",
  "actualArrivalUtc": null,
  "terminal": "2",
  "gate": "B14",
  "delayReason": "Late inbound aircraft",
  "lastUpdatedUtc": "2026-06-11T09:50:00+00:00",
  "message": null
}
```

### Example — unknown flight

`GET /flights/status?flightNumber=SK999&date=2026-06-11`

```json
{
  "flightNumber": "SK999",
  "date": "2026-06-11",
  "status": "Unknown",
  "source": null,
  "message": "No status available from any provider for flight SK999 on 2026-06-11."
}
```

---

## 7. Deterministic stub data set

| Flight | AeroTrack                                              | QuickFlight                         | Winner & result            |
| ------ | ------------------------------------------------------ | ----------------------------------- | -------------------------- |
| SK100  | `ACTIVE`, dep +5 min, updated 10:00                    | `ON_SCHEDULE`, updated 10:05        | QuickFlight → **OnTime**   |
| SK200  | `DELAYED`, dep +45 min, gate/terminal/reason, upd 09:50| `LATE`, updated 09:30               | AeroTrack → **Delayed**    |
| SK300  | `CANCELLED`, updated 08:00                             | *(no response)*                     | AeroTrack → **Cancelled**  |
| SK400  | `DIVERTED` to `LHR`, updated 13:15                     | *(no response)*                     | AeroTrack → **Diverted**   |
| SK500  | *(no response)*                                        | `ON_SCHEDULE`, updated 11:00        | QuickFlight → **OnTime**   |
| SK999  | *(no response)*                                        | *(no response)*                     | none → **Unknown**         |

This set exercises every unified status, both single‑provider and dual‑provider paths,
timestamp‑based selection, and the unknown path.
