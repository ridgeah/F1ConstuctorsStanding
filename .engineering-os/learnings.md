# EngineeringOS learnings

Append durable lessons only. No secrets, tokens, or personal data.

Default: commit this file so a later session can see a mistake that already happened. The team can opt out.

| Date | Mistake class | Times seen | Encoded as |
| --- | --- | --- | --- |
| 2026-12-29 | SPA docs hide the real contract; fetch the OpenAPI or live JSON before modelling | 1 | README names the endpoint; tests use the live JSON shape |
| 2026-12-29 | `dotnet sln add` can report success while leaving the solution empty | 1 | Solution file is checked with `dotnet sln list` after scaffolding |
| 2026-12-29 | Blazor `FocusOnNavigate` draws a visible outline on the page heading | 1 | Home page does not use FocusOnNavigate |
| 2026-12-29 | Paginated f1api.dev lists return 404 past the last offset, and `total` is the page length | 1 | Drivers client pages until a short page or a later-page 404; tests cover a full page then 404 |
