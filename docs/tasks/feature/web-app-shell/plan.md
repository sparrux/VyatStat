# Plan

Issue: #32. The frame of the application: addresses, layout, the button "A" and the theme. The blocks of the pages are
placeholders on sample data; #33–#37 and #65 fill them.

## Significant decisions

- The order is the same on a desktop and a phone: search and "A" on top, the timeline, the event. This replaces the
  sketch where "A" was fixed at the bottom left of a phone.
- The actions of an event are the "⋯" menu next to the main button everywhere, there is no separate block on a desktop.
- `/` and `/events/<id>` are one route, so the page and its timeline stay when another event is selected.
- On a phone a page opened by the link of an event is scrolled to the event.
- There is no "A" on the sign-in pages: they use the theme of the system or the one chosen before.
- The invitation code is in the fragment of the address, so it does not get into the logs of the server.
- The logo is a stock picture: replace `projects/app/public/logo.svg` with a square one, the size is set by the layout.

## 1. Addresses, layout and the button "A"

- **Status:** Done

## 2. Review, tests, documentation

- **Status:** Done
