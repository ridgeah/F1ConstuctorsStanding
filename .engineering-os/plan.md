# Plan: Driver session graphs

**Tier:** 3
**Goal:** Let a visitor open a driver's season results, choose a race and session, and see lap times, tyre strategy and pit stops, with optional comparison against one other driver.
**Stacks:** blazor, csharp, api (OpenF1 consumer), ui-ux
**Acceptance criteria:**
- One PR against `main` with the spec title and one commit per required work package.
- Graphs from 2023 onwards for Race, Qualifying and sprint sessions that exist.
- Comparison is exactly one other driver from a dropdown; none returns to the single-driver view.
- Mapping uses calendar times and OpenF1 session driver numbers.
- Lazy Chart.js, shared OpenF1 limiter and cache, reserved chart height, data tables, mobile and keyboard support.

**Non-goals:**
- WP5 optional extras, weekend-page panel, whole-field comparison, new routes, backend, live timing, merge, deploy, copied tutorial code.

## Shape

- **Types and boundaries:** Core owns OpenF1 graph client, limiter, cache, mapping and chart-data preparation. Web owns `DriverSessionGraphs`, `ChartService` and `gridline-charts.js`. Headshot `OpenF1Client` stays, but shares the limiter.
- **Seams under test:** `SessionGraphResolver`, `OpenF1SessionGraphClient`, `SessionGraphService`, `OpenF1RequestLimiter`; Node tests for chart helpers; browser checks of the driver page.
- **Subtract first:** none. Keep `OpenF1Client` fallback behaviour and `publish-static.sh` unchanged.

## Slices

Each work package is one commit and must build and pass tests.

### Slice 1: OpenF1 session data layer

- **Delivers:** Typed client, meeting/session/driver mapping, shared limiter, cache, in-flight dedupe.
- **Blocked by:** none
- **Files:** `Core/ISessionGraphClient.cs`, `Core/OpenF1SessionGraphClient.cs`, `Core/SessionGraphModels.cs`, `Core/SessionGraphService.cs`, `Core/SessionGraphResolver.cs`, `Core/OpenF1RequestLimiter.cs`, `Core/OpenF1Client.cs`, `Web/Program.cs`, `tests/F1Constructors.Core.Tests/SessionGraphTests.cs`
- **Interface:** `ISessionGraphService.ResolveWeekendAsync`, `LoadChartAsync`
- **Check:** xUnit cases listed in the spec
- **Verify:** `dotnet test`

### Slice 2: Lap time graphs

- **Delivers:** Panel, View graph buttons, session picker, one-driver comparison dropdown, lap chart, table.
- **Blocked by:** Slice 1
- **Files:** `Driver.razor`, `DriverSessionGraphs.razor`, `ChartService.cs`, `gridline-charts.js`, `Program.cs`, `app.css`, `Display.cs`, `tests/js/gridline-charts.test.mjs`
- **Check:** `dotnet test`; `node --test`; browser open both ways
- **Verify:** no graph requests until the panel opens

### Slice 3: Tyre strategy and pit stops

- **Delivers:** Remaining chart types, legends, tables, empty pit state.
- **Blocked by:** Slice 2
- **Files:** `DriverSessionGraphs.razor`, `gridline-charts.js`, `SessionGraphService.cs`, `app.css`, tests
- **Check:** stint intervals, pit duration fallback, empty pits
- **Verify:** China 2025 all three charts, with and without a comparison driver

### Slice 4: Mobile, accessibility, documentation

- **Delivers:** Verification fixes, README, footer attribution, screenshots, Lighthouse.
- **Blocked by:** Slice 3
- **Files:** `DriverSessionGraphs.razor`, `app.css`, `README.md`, `MainLayout.razor`
- **Check:** spec verification suite
- **Verify:** 375 and 1280, reduced motion, Lighthouse CLS and accessibility

## Isolation

Work proceeds sequentially on `cursor/driver-session-graphs-e2d1`. Slices share CSS, the chart module and Core services.

## Checkpoints

- [x] Shape exit criteria met
- [x] Each slice verified before the next
- [x] Verify gates run after the last edit
- [x] Review: acceptance criteria, blast radius, and secret scan
- [x] Re-verify after any review fix, then integrate
