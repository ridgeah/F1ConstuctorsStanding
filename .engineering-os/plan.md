# Plan: 2026 drivers' championship page

**Tier:** 3
**Goal:** Add a 2026 drivers' championship page beside the existing constructors page.
**Acceptance criteria:**
- Nav between `/` and `/drivers`; constructors behaviour unchanged
- Drivers page loads every 2026 driver from f1api.dev, sorted by position, with the agreed columns and gap to leader
- Loading, empty, and error states; desktop and iPhone width
- Direct refresh on `/drivers` works
- Tests for client, mapping, and gap
- README mentions the drivers page and keeps the live link and owner line

**Non-goals:**
- Photos, filters, driver detail pages, season picker, constructors pagination, deploy

## Shape

- **Types and boundaries:**
  - `DriverStanding(int Position, string DriverId, string DriverName, int? CarNumber, string TeamId, string TeamName, string? Nationality, decimal Points, int Wins, decimal GapToLeader)`
  - `DriversChampionship(int Season, IReadOnlyList<DriverStanding> Standings)` with `IsEmpty`
  - `IDriversChampionshipClient.GetAsync(int season, CancellationToken cancellationToken = default)`
  - `DriversChampionshipException` for transport, HTTP (except 404), and malformed JSON
  - JSON DTOs stay internal to `F1Constructors.Core`
  - UI owns Loading / Ready / Empty / Error
- **Seams under test:** `IDriversChampionshipClient` with injected `HttpClient` and stubbed `HttpMessageHandler`
- **Subtract first:** none; constructors client and Home page stay as they are

## Slices

### Slice 1: Client maps one drivers page

- **Delivers:** A caller can request season 2026 and receive mapped driver rows from a live-shaped payload.
- **Blocked by:** none
- **Files:** `src/F1Constructors.Core/*`, `tests/F1Constructors.Core.Tests/*`
- **Interface:** consumes sample JSON; produces `DriversChampionship`
- **Check:** failing test asserting Antonelli position 1, number 12, Italy, Mercedes, 442 points, 10 wins; fractional points survive
- **Verify:** `dotnet test`

### Slice 2: Client pages until every driver is loaded

- **Delivers:** All drivers appear even when the API returns multiple `limit`/`offset` pages. `total` is not treated as the field size.
- **Blocked by:** Slice 1
- **Files:** `DriversChampionshipClient.cs`, tests
- **Interface:** same `GetAsync`
- **Check:** stub returns two full pages then a short page; result contains every driver, requested with increasing offset
- **Verify:** `dotnet test`

### Slice 3: Empty, missing, and failed responses plus gap to leader

- **Delivers:** 404 or empty list is empty; network/HTTP/invalid JSON throw; gap is leader points minus row points
- **Blocked by:** Slice 2
- **Files:** client, `DriversChampionship`, tests
- **Interface:** same `GetAsync`
- **Check:** tests for 404, empty, 500, 429, invalid JSON, later-page failure, gap 0 for leader and 101 for 442 vs 341
- **Verify:** `dotnet test`

### Slice 4: Drivers page, nav, and README

- **Delivers:** `/drivers` shows loading then the table or empty/error; nav switches pages; README documents the page
- **Blocked by:** Slice 3
- **Files:** `Drivers.razor`, `MainLayout.razor`, `Program.cs`, `app.css`, `README.md`
- **Interface:** page consumes `IDriversChampionshipClient`
- **Check:** `dotnet build`; browser shows real 2026 rows; `/drivers` refresh works
- **Verify:** browser desktop and iPhone width; constructors `/` still shows constructors table

## Checkpoints

- [ ] Shape exit criteria met
- [ ] Each slice verified before the next
- [ ] Verify gates run after the last edit
- [ ] Review: acceptance criteria, blast radius, and secret scan
- [ ] Re-verify after any review fix, then integrate
