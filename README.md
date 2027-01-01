# Gridline

Unofficial Formula 1 companion for fans. Gridline is an unofficial, non-commercial fan project. It is not associated with Formula 1, the FIA, or any team. Formula 1, team names and logos are trademarks of their respective owners. Driver images and team logos remain the property of their respective owners. Data comes from the public f1api.dev service and, for driver headshots and session graphs, [OpenF1](https://openf1.org/).

**Live site:** [https://constructors-standings.vercel.app](https://constructors-standings.vercel.app)

Blazor WebAssembly app that shows championship standings, a local-time race calendar, weekend results, and driver, team, and circuit pages from [f1api.dev](https://f1api.dev). The default season rolls over automatically. Favourites stay on the device. There is no sign-in and no backend.

Page motion uses vanilla [Motion](https://motion.dev) 15.1.0, loaded lazily from `https://cdn.jsdelivr.net/npm/motion@15.1.0/+esm`. Agent guidance is pinned from [motiondivision/ai-kit](https://github.com/motiondivision/ai-kit/tree/293de53a125d2f1626a5a315fe33d99b0b5349a6) at commit `293de53a125d2f1626a5a315fe33d99b0b5349a6` (`motion-ai` 14.5.0, MIT) in `.cursor/skills/motion/` and `.claude/skills/motion/`. The pinned `+esm` build currently exports `animate` and `inView`; stagger, hover and press are implemented in `src/F1Constructors.Web/wwwroot/js/gridline-motion.js`.

## Images

Driver portraits and team logos resolve in this order: a local file listed in `src/F1Constructors.Web/wwwroot/images/manifest.json`, then an OpenF1 headshot for seasons from 2023, then the `driver.image` URL from f1api.dev, then initials or a team-coloured badge.

To add or replace a driver image or team logo:

1. Put the file in `src/F1Constructors.Web/wwwroot/images/drivers/` or `images/teams/`. Use `.webp`, `.avif`, `.png`, `.jpg` or `.svg`. Keep thumbnails at most 40 KB, profile images at most 120 KB, and logos at most 30 KB.
2. Record the exact f1api.dev `driverId` or `teamId` in `manifest.json`, with `src`, `credit`, `sourceUrl` and `licence`. Use a season key such as `"2025"` when the artwork changed that year.
3. Keep `src` under `images/drivers/` or `images/teams/`. Do not use remote URLs in the manifest.
4. Set `"remoteDriverImages": false` to hide Formula 1-hosted headshots and skip OpenF1.

The site currently launches with team-coloured badges until logo files are supplied. Do not add the official Formula 1 logo.

The Vercel site is deployed manually from the published static `wwwroot` output. Direct loads of client routes use the SPA fallback in `vercel.json`.

## Pages

- `/` — home: next race countdown, latest result, top of both championships
- `/calendar` — every round with session times in the visitor's local time zone
- `/races/{season}/{round}` — race and qualifying results, plus sprint where held
- `/constructors` — constructors' championship
- `/drivers` — drivers' championship
- `/driver/{id}`, `/team/{id}`, `/circuit/{id}` — profiles and season results. From 2023 onwards, **View graph** on a driver season row expands that race in place and shows lap times, tyre strategy and pit stops, with comparison against one other driver from the same session.
- `/favourites` — drivers and teams starred on this device

Add `?season=2025` to switch year. The season picker writes that query.

## Data

`GET https://f1api.dev/api/current` and the matching season, standings, results, and profile endpoints.

The API allows browser `GET` requests from any origin. Gridline caches responses in memory and `localStorage`, stays well under the published limit of 100 requests per 10 minutes, and shows labelled stale data if a refresh fails.

Session graphs use [OpenF1](https://openf1.org/) from the 2023 season onwards. Chart data loads only after the visitor opens the analysis panel. Chart.js 4.6.5 is loaded lazily from `https://cdn.jsdelivr.net/npm/chart.js@4.6.5/+esm`. OpenF1 requests share a limiter of at most two requests per second and 28 requests per rolling minute. Seasons before 2023 keep the existing results table and do not request graph data. The OpenF1 tutorial by Attila Bordan was used as a behavioural reference only; no tutorial code or screenshots are included.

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
