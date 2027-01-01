# Plan: Gridline Motion animations and media assets

**Tier:** 3
**Goal:** Add F1-style Motion animations, driver portraits and team logos or badges to Gridline.
**Stacks:** ui-ux, blazor, csharp, api (consumer)
**Acceptance criteria:**
- One PR against `main` with the spec title and one commit per work package.
- Motion 15.1.0 loads lazily; existing routes, seasons, favourites and status states still work.
- Images resolve local manifest → OpenF1 (2023+) → f1api.dev → fallback.
- Reduced motion, keyboard, contrast, CLS and mobile layout checks pass.

**Non-goals:**
- React, new routes, accounts, backend, live timing, light mode, sound, video, official F1 logo or typeface, invented image URLs, unlicensed copied assets, merge, deploy.

## Shape

- **Types and boundaries:** Core owns image mapping, URL validation, manifest parsing, OpenF1 matching and cache-key versions. Web owns `MotionService`, `MediaService`, `DriverAvatar`, `TeamLogo` and `CountUp`. `gridline.js` stays for focus and storage. `gridline-motion.js` owns presets.
- **Seams under test:** Core xUnit with `StubHttpMessageHandler`; `node --test` for pure motion helpers; browser checks of routes, reduced motion, CDN block and image fallback.
- **Subtract first:** none. Keep `gridline.js` unchanged.

## Slices

Each work package is one commit and must build and pass tests.

### Slice 1: Motion runtime and pinned guidance

- **Delivers:** Lazy Motion load, page transition, reduced-motion handling, AI Kit files.
- **Blocked by:** none
- **Files:** `Web/wwwroot/js/gridline-motion.js`, `Web/MotionService.cs`, `Web/Program.cs`, `Web/Layout/MainLayout.razor`, `Web/wwwroot/css/app.css`, `Web/_Imports.razor`, `.cursor/`, `.claude/`, `README.md`, `vercel.json`
- **Interface:** `MotionService.SyncAsync(string key)`
- **Check:** `dotnet test`; `node --test`; browser navigate and block CDN
- **Verify:** content stays visible if Motion fails

### Slice 2: Broadcast visual details

- **Delivers:** Carbon, speed lines, chequer, motion tokens, portrait/logo slots, nav indicator.
- **Blocked by:** Slice 1
- **Files:** `Web/wwwroot/css/app.css`, `Web/Layout/MainLayout.razor`
- **Check:** screenshots at 375 and 1280; keyboard focus
- **Verify:** no page overflow

### Slice 3: Image data, manifest and shared components

- **Delivers:** DriverAvatar and TeamLogo with fallbacks.
- **Blocked by:** Slice 1
- **Files:** Core mapping, OpenF1 client, `MediaManifest`, `MediaService`, components, tests, `manifest.json`
- **Interface:** `IMediaLookup.ResolveDriverAsync` / `ResolveTeam`
- **Check:** xUnit cases listed in the spec
- **Verify:** blocked image falls back without layout shift

### Slice 4: Home and standings animation

- **Delivers:** Lights-out, pit-board, row entrance, FLIP, CountUp, portraits on Home and tables.
- **Blocked by:** Slices 2 and 3
- **Files:** `Home.razor`, `Constructors.razor`, `Drivers.razor`, `CountUp.razor`, motion JS/CSS
- **Check:** season switch, reduced motion, 375 px tables
- **Verify:** countdown does not replay animation

### Slice 5: Profile heroes

- **Delivers:** Two-column driver and team heroes with images.
- **Blocked by:** Slice 4
- **Files:** `Driver.razor`, `Team.razor`, `app.css`
- **Check:** current, historical, unknown IDs at 375 and 1280
- **Verify:** reused component updates image

### Slice 6: Weekend, calendar, circuit, favourites

- **Delivers:** Podium images and reveal, tab animation, calendar disclosure, favourite removal without reload.
- **Blocked by:** Slice 5
- **Files:** weekend/calendar/circuit/favourites pages and shared components
- **Check:** China sprint weekend, future weekend, favourite add/remove
- **Verify:** removal persists without loading flash

### Slice 7: Document and verify

- **Delivers:** README, footer attribution, full verification evidence.
- **Blocked by:** Slice 6
- **Files:** `README.md`, `MainLayout.razor`, verification fixes
- **Check:** spec verification suite
- **Verify:** Lighthouse, screenshots, recording

## Isolation

Work proceeds sequentially on `cursor/gridline-motion-assets-c493` in this Cloud Agent checkout. Slices share CSS, layout and the motion module.

## Checkpoints

- [x] Shape exit criteria met
- [x] Each slice verified before the next
- [x] Verify gates run after the last edit
- [x] Review: acceptance criteria, blast radius, and secret scan
- [x] Re-verify after any review fix, then integrate
