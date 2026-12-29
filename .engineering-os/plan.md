# Plan: Gridline broadcast redesign

**Tier:** 3
**Goal:** Redesign Gridline as a dark, TV-broadcast motorsport companion that works first on a phone.
**Stacks:** ui-ux, blazor, csharp
**Acceptance criteria:**
- Every page uses a new dark, broadcast-style motorsport theme with team colour accents.
- Mobile has a bottom tab bar with every section reachable; desktop has a clean top or side navigation.
- Home leads with a bold hero for the next race, or the champions in the off-season.
- Calendar is compact and scannable, with session times available per round.
- Results highlight the podium and keep the full classification.
- Standings, driver, team, circuit and favourites pages are redesigned to match.
- All existing features, routes, favourites and loading/empty/error/stale states still work.
- Accessible contrast, visible focus, reduced motion respected, no horizontal overflow at 375px.
- Out of scope: new features, light mode, official F1 logos or photos.

**Non-goals:**
- New data, routes, accounts, light mode, official F1 logos or photos, deploy, merge

## Shape

- **Types and boundaries:** Keep `IF1Catalog`, `SeasonContext`, `IFavouritesStore`, and all routes. Web owns theme tokens, shell navigation, and page markup. `Display.TeamClass` remains the team-colour seam.
- **Seams under test:** existing Core xUnit suite; browser checks of routes, favourites, season picker, and loading/empty/error/stale states.
- **Subtract first:** olive/amber tokens, home and footer caching copy, mobile scrolling pill nav, long calendar cards as the only calendar view.

## Slices

Each slice is a thin end-to-end behaviour, verifiable on its own.

### Slice 1: Dark broadcast shell and navigation

- **Delivers:** Every route sits in the new dark theme. Mobile shows a five-item bottom tab bar; desktop shows a clean top nav. Season picker, skip link, and unofficial notice still work.
- **Blocked by:** none
- **Files:** `wwwroot/css/app.css`, `wwwroot/index.html`, `Layout/MainLayout.razor`
- **Interface:** consumes `SeasonContext`; produces labelled nav links for `/`, `/calendar`, `/constructors`, `/drivers`, `/favourites`
- **Check:** browser at 375px and 1280px; keyboard tab through nav; no page overflow
- **Verify:** `dotnet build`; browser

### Slice 2: Home hero for in-season and off-season

- **Delivers:** Home opens with next race and countdown in season, or the two champions in the off-season. Caching copy is gone. Latest result and top of both tables remain.
- **Blocked by:** Slice 1
- **Files:** `Pages/Home.razor`, `Display.cs` if countdown formatting changes, `app.css`
- **Interface:** consumes `HomeSnapshot`
- **Check:** default 29 Dec 2026 shows champions; a mid-2026 clock shows next race and countdown
- **Verify:** browser

### Slice 3: Compact calendar with session times

- **Delivers:** Calendar is a scannable round list. Session times remain available per round.
- **Blocked by:** Slice 1
- **Files:** `Pages/Calendar.razor`, `app.css`
- **Interface:** consumes `SeasonCalendar`
- **Check:** each round shows name and race time; expanding a round reveals session times
- **Verify:** browser

### Slice 4: Podium-first weekend results

- **Delivers:** Race and sprint results show a podium, then the full classification. Qualifying stays complete. Session tabs still work.
- **Blocked by:** Slice 1
- **Files:** `Pages/Weekend.razor`, `Components/ResultTable.razor`, `Components/QualifyingTable.razor`, `app.css`
- **Interface:** consumes `WeekendResults`
- **Check:** a completed round shows P1–P3 and the rest of the table; China still has sprint tabs
- **Verify:** browser

### Slice 5: Standings, entity, favourites, and status pages

- **Delivers:** Drivers, constructors, driver, team, circuit, favourites, and not-found pages match the new design. Favourites, season query, and loading/empty/error/stale states still work.
- **Blocked by:** Slice 1
- **Files:** remaining pages and shared components, `app.css`, `README.md` if the visual description changes
- **Interface:** existing page models and favourite store
- **Check:** star a driver, reload favourites; switch season; confirm stale/error/empty panels still render
- **Verify:** `dotnet test`; browser desktop and mobile

## Isolation

The Cloud Agent harness uses one checkout, and `.engineering-os/state.md` is gitignored there. Work proceeds on `cursor/gridline-broadcast-redesign-ab62` in this checkout. Slices share CSS and layout, so they run sequentially rather than in parallel worktrees.

## Checkpoints

- [x] Shape exit criteria met
- [x] Each slice verified before the next
- [x] Verify gates run after the last edit
- [ ] Review: acceptance criteria, blast radius, and secret scan
- [ ] Re-verify after any review fix, then integrate
