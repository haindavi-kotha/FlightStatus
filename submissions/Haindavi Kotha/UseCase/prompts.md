# Prompts log

Every significant prompt used while building this solution, with notes on what was
**accepted**, **rejected**, or **adjusted**. The work was done spec-first: the contract
in `spec.md` was authored and committed before any implementation.

---

### 1. Analyse the brief and capture assumptions
> "Read the Flight Status brief. Before writing code, list the assumptions a careful
> engineer would make explicit — timestamp handling, the 15-minute boundary, tie-breaking
> when both providers update at the same time, and how to treat a provider that fails."

**Accepted:** the assumption set in `spec.md §1` (UTC everywhere, `<= 15 min` = OnTime,
ties resolve to first registered provider, provider failure = "no response").
**Adjusted:** Copilot initially treated "no data" as an error; I changed it to a `200`
with `Unknown` because it is a valid business outcome, not a client/server fault.

### 2. Define the data model and interfaces first
> "Draft `spec.md`: the unified status enum, the raw provider response, the API result
> DTO, and the three interfaces (`IFlightStatusProvider`, `IFlightStatusNormalizer`,
> `IFlightStatusService`). Include both providers' native vocabularies and the HTTP
> contract with examples."

**Accepted:** the record/interface shapes and the vocabulary tables.
**Rejected:** an early suggestion to make providers return the *unified* status directly —
that would have leaked normalisation into each provider. Kept a single normalisation layer.

### 3. Provider abstraction + deterministic stubs
> "Create `IFlightStatusProvider` and two stub implementations. AeroTrack returns verbose
> detail (actual times, gate, terminal, delay reason) in its own vocabulary; QuickFlight
> returns minimal status + scheduled times only. Hardcode a small deterministic data set
> that exercises every unified status and both single- and dual-provider paths."

**Accepted:** the dictionary-backed stubs and the SK100–SK999 data set.
**Adjusted:** tuned `lastUpdatedUtc` values so SK100 demonstrates QuickFlight winning on
freshness while SK200 demonstrates AeroTrack winning — making the selection rule visible.

### 4. Normalisation layer (both vocabularies + 15-minute rule)
> "Implement `FlightStatusNormalizer`. Map AeroTrack and QuickFlight vocabularies to the
> unified enum. Cancelled/Diverted take precedence over timing. For operating flights with
> actual times, apply the 15-minute rule on departure OR arrival; treat exactly 15 minutes
> as OnTime."

**Accepted:** the per-provider `switch` mapping and the shared `ApplyTimingRule` helper.
**Adjusted:** made the threshold comparison strictly `> 15 min` so the boundary case is
OnTime, and exposed `OnTimeThreshold` as a constant for the tests to reference.

### 5. Aggregation service (selection + graceful failure)
> "Implement `FlightStatusService`: call all providers in parallel, swallow and log
> individual failures, pick the response with the latest `lastUpdatedUtc`, normalise it,
> and project to `FlightStatusResult`. Return Unknown with a message when nothing usable
> comes back."

**Accepted:** `Task.WhenAll` fan-out with a per-provider try/catch and structured logging.
**Rejected:** a suggestion to abort the whole request on the first provider exception —
replaced with isolate-and-continue so one bad provider never fails the lookup.

### 6. Endpoint, validation and DI wiring
> "Map `GET /flights/status` in Minimal API. Validate that flightNumber and date are
> present and that date is `yyyy-MM-dd`; return 400 (ProblemDetails) otherwise. Register
> both providers against the interface and inject `IEnumerable<IFlightStatusProvider>` so
> the endpoint never references a concrete type. Add CORS for the Angular dev server and
> a global exception handler."

**Accepted:** the validator, `Results.ValidationProblem`, DI registrations and CORS policy.
**Adjusted:** moved validation into a separate `FlightStatusRequestValidator` so the rules
are unit-testable independently of the HTTP pipeline.

### 7. Test matrix
> "Write xUnit tests covering: every normalisation mapping for both vocabularies, the
> 15-minute boundary (14/15/16 min), provider selection by timestamp, single- and
> no-provider paths, a failing provider, request validation, and the HTTP contract
> end-to-end with WebApplicationFactory."

**Accepted:** the `[Theory]`-driven mapping tests, the `FakeProvider` test double, and the
`WebApplicationFactory<Program>` integration tests. All 45 tests pass.
**Adjusted:** added explicit boundary tests at 15 and 16 minutes after the first draft only
checked a single delayed case.

### 8. Angular UI
> "Build an Angular 18 standalone app: a search form (flight number + date picker) and a
> result card with colour coding (green OnTime, amber Delayed, red Cancelled/Diverted,
> grey Unknown). Show AeroTrack-only fields (gate, terminal, delay reason) only when
> present. Handle loading and API error states. Talk to the API via a typed service."

**Accepted:** the `FlightSearchComponent` / `FlightResultCardComponent` split, the typed
`FlightStatusService`, and the status-to-colour mapping.
**Adjusted:** rendered optional fields with `*ngIf="result.x as x"` so absent fields are
hidden entirely, and added a friendly message for `status === 0` (API unreachable).

### 9. Documentation
> "Write a README with prerequisites, run/test steps, example curl calls, and the
> architecture decisions. Keep assumptions traceable back to spec.md."

**Accepted:** the README structure and curl examples.
