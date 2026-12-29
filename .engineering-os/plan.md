# Plan: Gridline F1 enthusiast app

**Tier:** 3
**Goal:** Expand the 2026 standings POC into a cached, unofficial F1 companion with home, calendar, results, seasons, entity pages, and device favourites.
**Stacks:** csharp, blazor, api (consumer)
**Acceptance criteria:**
- Home shows next race countdown, latest result, top of both championships
- Calendar lists every round with session times in the visitor's local zone
- Completed rounds show race, qualifying, and sprint results where held
- Season picker switches standings, calendar, and results; default season rolls over, including off-season and unpublished next season
- Driver, team, and circuit pages show details and season results, linked from standings and results
- Favourites persist on the device across reloads
- Cached data; loading, empty, error-with-retry; stale cache labelled on API failure
- Existing standings and `/drivers` keep working; Vercel refresh of deep links works
- Distinctive polished mobile and desktop UI, accessible nav, original branding, unofficial notice
- Out of scope: accounts, community, live timing, news, paid data

**Non-goals:**
- Backend, sign-in, live timing, news, official F1 logos or driver photos, automatic Vercel deploy

## Shape

- **Types and boundaries:**
  - Keep `IConstructorsChampionshipClient` / `IDriversChampionshipClient` and their models
  - Add `IClock`, `IResponseCache`, `SeasonResolver`, `IF1Catalog`
  - Page models: `SeasonInfo`, `SeasonCalendar`, `RaceWeekend`, `SessionTime`, `WeekendResults`, `HomeSnapshot`, `DriverPage`, `TeamPage`, `CircuitPage`, `CachedResult<T>`
  - JSON DTOs stay internal to Core
  - Web owns routing, local time display, favourites UI, loading/empty/error/stale
- **Seams under test:** stubbed `HttpMessageHandler`; `IClock`; `IResponseCache`; `SeasonResolver`; favourites store
- **Subtract first:** hardcoded `Season = 2026` on pages; `/` as constructors table; two-item nav; "Live standings" copy

## Slices

### Slice 1: Default season rollover

- **Delivers:** A caller can resolve the default season for a given instant, including 29 Dec 2026 staying on 2026
- **Blocked by:** none
- **Files:** `SeasonResolver.cs`, `IClock.cs`, tests
- **Interface:** consumes current calendar + next-year calendar; produces `int season`
- **Check:** failing tests for in-season, off-season with no 2027, off-season with 2027 calendar, pre-season with empty standings
- **Verify:** `dotnet test`

### Slice 2: Calendar maps every round and UTC session times

- **Delivers:** Season calendar with 23 rounds, sprint flags, and UTC instants; null times stay null
- **Blocked by:** none
- **Files:** calendar client/models, sample JSON, tests
- **Interface:** `GetCalendarAsync(season)`
- **Check:** Australia race `2026-03-08T04:00:00Z`; China has sprint; round 16 time is null; 2027 404 is empty
- **Verify:** `dotnet test`

### Slice 3: Weekend results including sprint and DNF

- **Delivers:** Race, qualifying, and optional sprint classifications for a round
- **Blocked by:** Slice 2
- **Files:** results client, tests
- **Interface:** `GetWeekendAsync(season, round)`
- **Check:** Australia winner Russell; quali Q3 times; China sprint present; Australia sprint 404 means no sprint; DNF position null
- **Verify:** `dotnet test`

### Slice 4: Cache, TTL, and stale fallback

- **Delivers:** Repeat reads hit cache; failed refresh returns stale labelled data; 429 does not wipe cache
- **Blocked by:** Slices 2–3
- **Files:** `IResponseCache`, catalog wrapper, tests
- **Interface:** cache get/set; catalog methods return `CachedResult<T>`
- **Check:** second call does not HTTP; fetch throw after success returns stale; first-call failure throws
- **Verify:** `dotnet test`

### Slice 5: Home snapshot

- **Delivers:** Next race, latest result, top 3 of both championships for the resolved season
- **Blocked by:** Slices 1–4
- **Files:** `F1Catalog`, tests
- **Interface:** `GetHomeAsync(season?)`
- **Check:** 29 Dec 2026 has no next race, latest Abu Dhabi, leaders Antonelli and Mercedes; in-season fixture has a next race
- **Verify:** `dotnet test`

### Slice 6: Driver, team, and circuit pages

- **Delivers:** Entity details plus season results without fetching every round
- **Blocked by:** Slice 2
- **Files:** entity clients, tests
- **Interface:** `GetDriverAsync`, `GetTeamAsync`, `GetCircuitAsync`
- **Check:** Antonelli 2026 results include sprint at China; Mercedes lists Russell and Antonelli; Albert Park details map integer length
- **Verify:** `dotnet test`

### Slice 7: Favourites persist

- **Delivers:** Toggle driver/team favourite and read it back after a new store instance
- **Blocked by:** none
- **Files:** `IFavouritesStore`, in-memory and localStorage implementations, tests
- **Interface:** `GetAsync` / `ToggleDriverAsync` / `ToggleTeamAsync`
- **Check:** toggle on, new store over same backing, still favourited
- **Verify:** `dotnet test`

### Slice 8: App shell, routes, standings, season picker

- **Delivers:** Home at `/`, constructors at `/constructors`, drivers at `/drivers`, picker, nav, unofficial footer
- **Blocked by:** Slices 1, 4, 7
- **Files:** Web pages, layout, `Program.cs`, CSS, `vercel.json`
- **Interface:** pages consume `IF1Catalog` and season query
- **Check:** `dotnet build`; `/drivers` still lists 2026 drivers; constructors table on `/constructors`
- **Verify:** browser desktop and mobile

### Slice 9: Home, calendar, weekend, entity UI

- **Delivers:** Remaining pages with local times, links, favourites, loading/empty/error/stale
- **Blocked by:** Slices 5–8
- **Files:** remaining Razor pages, CSS, README
- **Interface:** catalog page models
- **Check:** browser: home off-season, calendar local times, China sprint tab, driver/team/circuit, favourite reload, deep link refresh
- **Verify:** browser desktop ~1280 and mobile ~390; `dotnet test`

## Checkpoints

- [x] Shape exit criteria met
- [x] Each slice verified before the next
- [x] Verify gates run after the last edit
- [x] Review: acceptance criteria, blast radius, and secret scan
- [x] Re-verify after any review fix, then integrate
