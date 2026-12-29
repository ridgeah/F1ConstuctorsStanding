# 2026 Constructors' Championship

POC using my eng skills library

**Live site:** [https://constructors-standings.vercel.app](https://constructors-standings.vercel.app)

Blazor WebAssembly app that shows the 2026 Formula 1 Constructors' Championship from [f1api.dev](https://f1api.dev).

The Vercel site was deployed with the Vercel CLI from the published static `wwwroot` output plus a `vercel.json` (SPA fallback and headers). It does not auto-redeploy from git.

This repository holds the application source. Generate the static site locally when you need to host it.

## Endpoint

`GET https://f1api.dev/api/2026/constructors-championship`

The API allows browser `GET` requests from any origin, so the WebAssembly app calls it directly.

## Run

Requires the .NET 11 SDK (`global.json` pins 11.0.101).

```bash
dotnet test
dotnet run --project src/F1Constructors.Web --urls http://127.0.0.1:5228
```

## Static hosting

Generate the published Blazor files so a static host can serve the app at `/`:

```bash
./scripts/publish-static.sh
```

That writes the site into `public/` (gitignored). After changing the UI or client, run the script again. Serve `public/` as the site root. For Vercel, add a `vercel.json` with `"outputDirectory": "public"` plus any SPA fallback and headers you need, then deploy that generated folder with the Vercel CLI.

## Projects

- `src/F1Constructors.Core` — typed client, models, and `IConstructorsChampionshipClient`
- `src/F1Constructors.Web` — Blazor WebAssembly UI
- `tests/F1Constructors.Core.Tests` — xUnit tests with a stubbed HTTP handler
- `scripts/publish-static.sh` — publishes the WebAssembly app into `public/`
