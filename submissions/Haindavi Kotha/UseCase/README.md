# SkyRoute — Flight Status

A full-stack Flight Status lookup feature. A support agent enters a flight number and a
date; the system queries two stubbed flight-data providers, normalises their differing
responses into a single unified status model, and displays the result.

- **Backend:** .NET 10 Minimal API
- **Frontend:** Angular 18 (standalone components)
- **Tests:** xUnit (unit + integration)

> The data model and interface contract were written **first** in [spec.md](spec.md)
> and committed before any implementation file.

---

## Repository layout

```
UseCase/
├── README.md              # this file
├── spec.md                # data model + interfaces (written first)
├── FlightStatus.slnx       # .NET 10 solution
├── FlightStatus.Api/       # .NET Minimal API
│   ├── Models/             # FlightStatusCode, RawProviderResponse, FlightStatusResult
│   ├── Providers/          # IFlightStatusProvider + AeroTrack & QuickFlight stubs
│   ├── Normalization/      # IFlightStatusNormalizer + FlightStatusNormalizer
│   ├── Services/           # IFlightStatusService + FlightStatusService (aggregation)
│   ├── Endpoints/          # endpoint mapping + request validator
│   └── Program.cs          # composition root (DI, CORS, error handling)
├── FlightStatus.Tests/     # xUnit tests (normalisation, selection, validation, e2e)
├── flight-status-ui/       # Angular app
├── prompts.md              # AI prompts used, accepted / rejected
└── reflection.md           # evaluator feedback, fixes, what I'd do differently
```

---

## Prerequisites

| Tool        | Version           | Notes                                  |
| ----------- | ----------------- | -------------------------------------- |
| .NET SDK    | 10.0+             | Builds and runs the API and tests      |
| Node.js     | 18.19+ or 20.11+  | Required by Angular 18 to run the UI   |
| npm         | 9+                | Ships with Node                        |

---

## Run the backend

```bash
cd FlightStatus.Api
dotnet run
```

The API starts at **http://localhost:5080** (see `Properties/launchSettings.json`).
OpenAPI is exposed at `http://localhost:5080/openapi/v1.json` in Development.

### Try it

```bash
# Both providers respond → later QuickFlight wins → OnTime
curl "http://localhost:5080/flights/status?flightNumber=SK100&date=2026-06-11"

# AeroTrack delayed, full detail (gate / terminal / delay reason)
curl "http://localhost:5080/flights/status?flightNumber=SK200&date=2026-06-11"

# Cancelled / Diverted / single-provider / unknown
curl "http://localhost:5080/flights/status?flightNumber=SK300&date=2026-06-11"
curl "http://localhost:5080/flights/status?flightNumber=SK400&date=2026-06-11"
curl "http://localhost:5080/flights/status?flightNumber=SK500&date=2026-06-11"
curl "http://localhost:5080/flights/status?flightNumber=SK999&date=2026-06-11"

# Validation → 400
curl -i "http://localhost:5080/flights/status?date=2026-06-11"
```

See [spec.md §7](spec.md) for the full deterministic stub data set.

---

## Run the tests

```bash
dotnet test
```

Covers the normalisation rules (both vocabularies + the 15-minute boundary), provider
selection (latest `lastUpdatedUtc` wins), single-/no-provider paths, graceful provider
failure, request validation, and the HTTP contract end-to-end.

---

## Run the frontend

```bash
cd flight-status-ui
npm install
npm start
```

The UI runs at **http://localhost:4200** and calls the API at
`http://localhost:5080` (configured in `src/environments/`). The backend already allows
CORS from `http://localhost:4200`. Start the backend first, then the UI.

Enter a flight number (e.g. `SK100`, `SK200`, `SK300`, `SK400`, `SK500`, or `SK999`)
and a date, then press **Check status**.

---

## Architecture decisions

1. **Provider abstraction + DI.** `IFlightStatusProvider` is the only type the endpoint
   and aggregation service know about. Both stubs are registered against the interface
   and injected as `IEnumerable<IFlightStatusProvider>`, so adding a third provider is a
   one-line DI change with no edits to the endpoint or service.
2. **Single normalisation layer.** `FlightStatusNormalizer` owns the vocabulary maps for
   **both** providers plus the 15-minute timing rule, keeping every mapping decision in
   one pure, unit-testable place.
3. **Aggregation isolated from transport.** `FlightStatusService` fans out to providers,
   isolates and logs individual failures, selects the freshest response, normalises and
   projects it. The HTTP layer stays thin.
4. **Errors vs. business outcomes.** Missing/invalid input → `400`. "No usable data" is a
   valid business outcome → `200` with `status = Unknown` and a message.
5. **Stable contract.** Enums serialise as strings; all times are UTC `DateTimeOffset`.

See [spec.md](spec.md) for the full data model, interfaces and assumptions, and
[reflection.md](reflection.md) for trade-offs.

---

## Copilot usage

GitHub Copilot was used throughout for scaffolding, normalisation/selection logic, the
test matrix, and the Angular components. Every significant prompt — and what was accepted
or rejected — is captured in [prompts.md](prompts.md). Code comments mark non-obvious
decisions (e.g. the 15-minute boundary and graceful-degradation paths).

## Assumptions

Stated up front in [spec.md §1](spec.md). Highlights: deterministic stubs (no real APIs
or secrets), UTC timestamps, the `<= 15 min` boundary counts as OnTime, latest
`lastUpdatedUtc` wins ties via stable ordering, and a failing provider is treated as
"no response" rather than failing the request.
