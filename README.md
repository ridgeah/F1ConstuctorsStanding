# Gridline

Unofficial Formula 1 companion for fans. Gridline is not associated with Formula 1, the FIA, or any team.

**Live site:** [https://constructors-standings.vercel.app](https://constructors-standings.vercel.app)

Blazor WebAssembly app that shows championship standings, a local-time race calendar, weekend results, and driver, team, and circuit pages from [f1api.dev](https://f1api.dev). The default season rolls over automatically. Favourites stay on the device. There is no sign-in and no backend.

Page motion uses vanilla [Motion](https://motion.dev) 15.1.0, loaded lazily from `https://cdn.jsdelivr.net/npm/motion@15.1.0/+esm`. Agent guidance is pinned from [motiondivision/ai-kit](https://github.com/motiondivision/ai-kit/tree/293de53a125d2f1626a5a315fe33d99b0b5349a6) at commit `293de53a125d2f1626a5a315fe33d99b0b5349a6` (`motion-ai` 14.5.0, MIT) in `.cursor/skills/motion/` and `.claude/skills/motion/`.

The Vercel site is deployed manually from the published static `wwwroot` output. Direct loads of client routes use the SPA fallback in `vercel.json`.

## Pages

- `/` — home: next race countdown, latest result, top of both championships
- `/calendar` — every round with session times in the visitor's local time zone
- `/races/{season}/{round}` — race and qualifying results, plus sprint where held
- `/constructors` — constructors' championship
- `/drivers` — drivers' championship
- `/driver/{id}`, `/team/{id}`, `/circuit/{id}` — profiles and season results
- `/favourites` — drivers and teams starred on this device

Add `?season=2025` to switch year. The season picker writes that query.

## Data

`GET https://f1api.dev/api/current` and the matching season, standings, results, and profile endpoints.

The API allows browser `GET` requests from any origin. Gridline caches responses in memory and `localStorage`, stays well under the published limit of 100 requests per 10 minutes, and shows labelled stale data if a refresh fails.

On 29 Dec 2026 the 2026 season is complete and 2027 is unpublished, so the default season stays 2026 and home shows an off-season state.

## Run

Requires the .NET 11 SDK (`global.json` pins 11.0.101).

```bash
dotnet test
dotnet run --project src/F1Constructors.Web --urls http://127.0.0.1:5228
```

## Static hosting

```bash
./scripts/publish-static.sh
```

That writes the site into `public/` (gitignored). Serve `public/` as the site root. `vercel.json` already contains the SPA fallback and the `application/wasm` header.

## Projects

- `src/F1Constructors.Core` — typed clients, season rollover, cache, and page models
- `src/F1Constructors.Web` — Blazor WebAssembly UI
- `tests/F1Constructors.Core.Tests` — xUnit tests with a stubbed HTTP handler
- `scripts/publish-static.sh` — publishes the WebAssembly app into `public/`
