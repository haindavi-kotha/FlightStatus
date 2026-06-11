# Reflection

## Approach

I worked **spec-first**: `spec.md` (data model, interfaces, vocabulary maps, the HTTP
contract and the assumption list) was authored and committed before any implementation
file, so the contract drove the code rather than the other way round. I then built the
backend bottom-up — models → providers → normaliser → aggregation service → endpoint —
testing each layer, and finished with the Angular UI and documentation.

## What went well

- **Clean seams.** The provider abstraction, the normalisation layer and the aggregation
  service are independent and individually testable. The endpoint depends only on
  `IFlightStatusService`; providers are injected as `IEnumerable<IFlightStatusProvider>`,
  so a third provider is a one-line DI change.
- **Deterministic, demonstrative stubs.** The SK100–SK999 data set exercises every unified
  status and both the dual-provider (timestamp selection) and single-provider paths.
- **Tests pin the rules.** 45 tests cover the vocabulary maps, the 15-minute boundary,
  selection by `lastUpdatedUtc`, graceful provider failure, validation and the HTTP
  contract end-to-end.

## Self-review against the eight dimensions

| Dimension | Self-assessment |
| --------- | --------------- |
| Analyze   | Assumptions stated up front in `spec.md §1`. |
| Architect | Interface-based providers, DI, normalisation isolated from aggregation. |
| Design    | Data model + interfaces written and committed before implementation. |
| Develop   | Backend builds and runs on .NET 10; spec implemented exactly. |
| Test      | Normalisation and selection logic covered, plus boundary and e2e tests. |
| Deploy    | README gives clean-clone run steps for API, tests and UI. |
| Operate   | Per-provider failure isolation + structured logging + global error handler. |
| Document  | `spec.md`, `README.md`, `prompts.md` and this file all present. |

## Things I would do differently with more time

1. **Frontend tests.** I omitted Karma/Jasmine specs to keep the UI lean and avoid extra
   tooling. With more time I'd add component tests for the colour mapping and the
   conditional rendering of AeroTrack-only fields.
2. **Provider timeouts / resilience.** The stubs are synchronous. Real providers would
   need per-call timeouts and a retry/circuit-breaker policy (e.g. Polly). The
   isolate-and-log seam is already in place to host that.
3. **Date semantics.** The stubs ignore the date for data selection (documented in
   `spec.md`). A real implementation would key data by flight **and** date.
4. **Normaliser vocabulary coupling.** The normaliser switches on the provider name. A
   future refactor could let each provider supply its own vocabulary map so the normaliser
   has zero knowledge of specific provider names.
5. **Correlation IDs.** Add a request/correlation id to logs for traceability across the
   provider fan-out.

## Evaluator feedback

_To be completed after the agentic evaluator returns feedback: what it flagged, what I
fixed, and what remained as a conscious trade-off._
