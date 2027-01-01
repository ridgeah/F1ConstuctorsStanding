# Plan: Inline session graphs

**Tier:** 2
**Goal:** Show session graphs beneath the selected race row without moving the page.
**Stacks:** blazor, csharp, ui-ux
**Acceptance criteria:**
- View graph expands one row in place.
- Top panel removed.
- Same chart controls remain inline.
- Close restores focus without scrolling.
- Browser checks at 375 and 1280.

**Non-goals:**
- New chart types, whole-field comparison, merge, deploy.

## Shape

- **Types and boundaries:** `Driver.razor` owns the open round. `DriverSessionGraphs` renders only inside the open details row.
- **Seams under test:** browser expansion, row switching, close/focus, keyboard; existing Core tests stay green.
- **Subtract first:** remove the top panel, Show graphs, race selector and previous/next controls.

## Slices

### Slice 1: Inline expandable rows

- **Delivers:** Graphs open under the clicked race.
- **Blocked by:** none
- **Files:** `Driver.razor`, `DriverSessionGraphs.razor`, `app.css`, `gridline.js`, `gridline-charts.js`, `ChartService.cs`, `README.md`
- **Check:** browser at 375 and 1280
- **Verify:** mid-page expand keeps the row in view

## Checkpoints

- [x] Shape exit criteria met
- [ ] Each slice verified before the next
- [ ] Verify gates run after the last edit
- [ ] Review: acceptance criteria, blast radius, and secret scan
- [ ] Re-verify after any review fix, then integrate
