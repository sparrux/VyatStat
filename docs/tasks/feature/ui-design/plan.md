# Plan

Issue: #29. The pages of 0.1.0 are agreed with the owner: what is on them and how they behave.
The result is [SCREENS](../../../ru/requirements/SCREENS.md); this file does not repeat it.

## Significant decisions

- The first style (dark neumorphism, 2026-12-22) was dropped on 2026-12-24 and does not apply.
- Functionality first, design after it. Colors, components and the showcase page are the next tasks (#30, #31), so the
  issue covers only the pages.
- The gray look of the timeline prototype is not a reference for the design. The owner checked its behaviour and
  accepted it on 2026-12-25.
- The pages are built on sample data first. Backend changes and the connection to the API come after them.

## 1. Agree the functionality of the pages

- **Status:** Done
- **What:** workspace, timeline, search, event information and form, members, button "A", sign-in and registration.
  Sketches of the owner: [structure](workspace-structure.png), [desktop](workspace-desktop.png),
  [phone](workspace-phone.png), [sign-in](sign-in.png).

## 2. Timeline prototype

- **Status:** Done
- **What:** [timeline-prototype.html](timeline-prototype.html), one file with made-up events: opens in a browser.

## 3. Documentation

- **Status:** Done
- **What:** SCREENS, ADR-020 (the system theme is the default), ROADMAP, USE_CASES, BACKLOG; issues updated.
