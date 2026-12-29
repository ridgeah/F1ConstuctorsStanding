# Plan: 2026 constructors championship Blazor WASM app

**Tier:** 3
**Goal:** Show the 2026 Formula 1 Constructors' Championship from f1api.dev in a phone-friendly Blazor WebAssembly app.
**Acceptance criteria:**
- Blazor WebAssembly on latest stable .NET that installs here
- Calls `GET https://f1api.dev/api/2026/constructors-championship`
- Table: position, team name, nationality, points, wins
- Phone and desktop layout
- Loading, error, and empty states
- Typed HttpClient behind `IConstructorsChampionshipClient`
- xUnit tests with stubbed handler and sample JSON
- Real standings render; screenshot captured

**Non-goals:**
- Drivers' championship, race calendar, auth, custom API proxy, season picker

## Shape

- **Types and boundaries:**
  - `ConstructorStanding(int Position, string TeamId, string TeamName, string? Country, decimal Points, int Wins)`
  - `ConstructorsChampionship(int Season, IReadOnlyList<ConstructorStanding> Standings)` with `IsEmpty`
  - `IConstructorsChampionshipClient.GetAsync(int season, CancellationToken cancellationToken = default)` returns `ConstructorsChampionship`
  - `ConstructorsChampionshipException` for transport, HTTP (except 404), and malformed JSON
  - JSON DTOs stay internal to `F1Constructors.Core`
  - UI owns view state: Loading / Ready / Empty / Error
- **Seams under test:** `IConstructorsChampionshipClient` with injected `HttpClient` and stubbed `HttpMessageHandler`
- **Subtract first:** replace the placeholder README after the app exists; no other dead code

## Slices

### Slice 1: Client maps 2026 standings JSON

- **Delivers:** A caller can request season 2026 and receive ordered standings with name, country, points, and wins.
- **Blocked by:** none
- **Files:** `F1Constructors.sln`, `src/F1Constructors.Core/*`, `tests/F1Constructors.Core.Tests/*`
- **Interface:** consumes sample JSON shaped like the live payload; produces `ConstructorsChampionship`
- **Check:** failing xUnit test that deserializes the live-shaped sample and asserts Mercedes position 1, 736 points, 13 wins, country Germany; fractional points `613.5` survive as decimal
- **Verify:** `dotnet test` passes for the mapping tests

### Slice 2: Client maps missing, empty, and failed responses

- **Delivers:** 404 or an empty `constructors_championship` array becomes an empty championship; network, 429, 500, and invalid JSON throw `ConstructorsChampionshipException` with a stable message
- **Blocked by:** Slice 1
- **Files:** `src/F1Constructors.Core/ConstructorsChampionshipClient.cs`, tests
- **Interface:** same `GetAsync`
- **Check:** failing tests for 404, empty array, 500, 429, and invalid JSON
- **Verify:** `dotnet test` passes

### Slice 3: Standings page renders loading, table, empty, and error

- **Delivers:** Opening the app shows a loading state, then the real table or a friendly empty/error message. Phone layout stacks or scrolls cleanly.
- **Blocked by:** Slice 2
- **Files:** `src/F1Constructors.Web/*`
- **Interface:** page consumes `IConstructorsChampionshipClient`; registers typed HttpClient with base address `https://f1api.dev/`
- **Check:** `dotnet build` succeeds; running app shows real 2026 rows
- **Verify:** browser screenshot of desktop and a narrow iPhone-width viewport

## Checkpoints

- [ ] Shape exit criteria met
- [ ] Each slice verified before the next
- [ ] Verify gates run after the last edit
- [ ] Review: acceptance criteria, blast radius, and secret scan
- [ ] Re-verify after any review fix, then integrate
