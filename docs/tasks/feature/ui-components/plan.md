# Plan

Issue: #31. The components that the pages of 0.1.0 need, in `@vyat/ui` and Storybook.

## Significant decisions

- Out of scope: the button "A" and the "⋯" menu (#64), the timeline (#65), cards of events, members and applications
  (#34–#37, inside the features).
- The look follows the approved [mockup](../ui-themes/styles.html). What the mockup does not have is designed right in
  Storybook, without a separate mockup.
- Date and time use the native fields of the browser.
- Fields keep the approved look without an outline. `--color-outline` is the edge of a checkbox and of a draft, and of a
  field when the system asks for more contrast.
- Browsers do not have the names of cities in Russian (Chrome gives `Moscow`), so the names of time zones are in
  `place-names.ts`.
- The tests of the stories run only in CI for now: there is no browser for them on the Mac of the owner (BACKLOG).

## 1. Storybook

- **Status:** Done
- **What:** Storybook 11 on Vite, a theme switch, accessibility checks.

## 2. Components

- **Status:** Done
- **What:**
  - tokens: colors, font, spacing and radii, shadows;
  - basic elements: button, icon, field, text, password and search inputs, checkbox, segmented control, select, time zone,
    badge, avatar, spinner;
  - cards: card, row, empty state, skeleton;
  - composite: tabs, popover card, question, date range, connection notice.

## 3. Review, tests, documentation

- **Status:** Done
- **What:** the review fixed the focus after a click outside the popover, a question over the popover, a date erased while
  it is typed, and the slow list of time zones. Stories cover the behaviour in a browser, unit tests cover the logic.
