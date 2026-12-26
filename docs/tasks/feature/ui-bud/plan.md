# Plan

Issue: #64. The button "A" and the "⋯" menu of an event as one component of `@vyat/ui`.

## Significant decisions

- The name is **Bud** («Бутон»): `vyat-bud` with `vyat-bud-item` inside.
- The button itself grows into the card out of its own corner, away from the nearest edges of the screen: down from the top
  right on a desktop, up from the bottom left on a phone. The face of the button stays in the corner.
- A section replaces the menu in the same card, with "Back" on top. There is no second card.
- Under the pointer the card opens and closes by itself. A click keeps it open: on the button, or on a section.
- It is a dialog, not an ARIA menu: sections hold forms and lists.
- Out of scope: the working profile card (#33) and the place on the page (#32). Here they are only examples in Storybook.

## 1. Component and stories

- **Status:** Done
- **What:** `Bud`, `BudItem`, stories of the user button and of the event menu.

## 2. Review, tests, documentation

- **Status:** Done
- **What:** tests of the behaviour in the stories; SCREENS and other mentions of the working name.
