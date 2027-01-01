# EngineeringOS learnings

Append durable lessons only. No secrets, tokens, or personal data.

Default: commit this file so a later session can see a mistake that already happened. The team can opt out.

| Date | Mistake class | Times seen | Encoded as |
| --- | --- | --- | --- |
| 2026-12-29 | SPA docs hide the real contract; fetch the OpenAPI or live JSON before modelling | 1 | README names the endpoint; tests use the live JSON shape |
| 2026-12-29 | `dotnet sln add` can report success while leaving the solution empty | 1 | Solution file is checked with `dotnet sln list` after scaffolding |
| 2026-12-29 | Blazor `FocusOnNavigate` draws a visible outline on the page heading | 1 | Home page does not use FocusOnNavigate |
| 2026-12-29 | Paginated f1api.dev lists return 404 past the last offset, and `total` is the page length | 1 | Drivers client pages until a short page or a later-page 404; tests cover a full page then 404 |
| 2026-12-29 | `<base href="/">` makes a skip link of `#main` navigate home | 1 | Skip link uses the current path and focuses `#main` |
| 2026-12-29 | Blazor renders boolean ARIA attributes as empty strings | 1 | `aria-selected` and `aria-pressed` are written as `"true"` or `"false"` |
| 2026-12-29 | f1api.dev `/api/current/next` is 404 after the last race, and `/api/2027` is 404 until the calendar is published | 1 | Default season stays on the completed year; home shows an off-season state |
| 2026-12-29 | A clock override cannot show the in-season home hero after every round already has a winner | 1 | In-season hero checks need calendar data without winners for future rounds, or a fixture clock plus unfinished rounds |
| 2026-12-29 | Podium cards that size to wrapped names can make P2 look taller than P1 | 1 | Podium uses equal name cards plus stepped gold/silver/bronze bases on a shared baseline |
| 2027-01-01 | Wrapping a standings name and country in a flex identity row concatenates the country onto the name | 1 | Keep `.team-country` as a block under the name |
| 2027-01-01 | Motion 15.1.0 `+esm` does not export stagger, hover or press | 1 | Pin the documented URL and implement the missing helpers locally |
| 2027-01-01 | A longer footer plus loading-to-content swap pushed CLS above 0.1 | 1 | Give `main` a viewport min-height so the footer stays put |
| 2027-01-01 | OpenF1 empty endpoints return HTTP 404 with `{"detail":"No results found."}` | 1 | Treat that 404 body and an empty JSON array as no data, not as a hard error |
