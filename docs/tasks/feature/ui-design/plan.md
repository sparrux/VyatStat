# Plan

Issue: #29. The style is agreed with the owner element by element, before any of it is implemented.
Record only significant decisions: details may change at any time.

Decisions so far (2026-12-22):

- **Style:** dark neumorphism (soft UI) on an almost monochrome interface; color appears only where it has a meaning.
- **Storybook stays the catalog** (ADR-014): an element is agreed first, then added to Storybook for manual testing.
  Navigation, menus and other complex components are discussed separately.
- **First screen after login:** the common event list.
- **Primary button** is light, almost white. **Accent** for links, focus and selection is blue.

Dark theme palette:

| Role | Value |
|---|---|
| Background | `#1C1C1C` |
| Card | `#2F2F2F`, border `#383838` |
| Sunken field | `#292929` |
| Secondary button | `#3E3E3E` to `#323232`, border `#454545` |
| Text: primary, secondary, inactive | `#EDEDED`, `#A8A8A8`, `#8C8C8C` |
| Blue, green, amber | `#8FB4F5`, `#8FD3A8`, `#F0C987` |
| Violet, pink, red | `#B9A5F2`, `#F2A0B0`, `#F28B82` |

Event statuses: draft is gray, published blue, in progress green, finished violet, cancelled red.
Amber is for warnings and pending applications, pink is in reserve.

Font: Geologica, weights 400 and 500, served from the project and not from Google.

Depth has three levels, and each has a meaning:

- **Raised:** cards, buttons, menus. An element inside a card has a weaker shadow than the card.
- **Flat:** the background and list rows.
- **Sunken:** input fields and pressed buttons.

Radius: 20 px for cards, 12 px for buttons. Every raised or sunken element has a thin border, because shadows alone
do not show its edge well enough. Keyboard focus is a blue outline.

Buttons: 44 px high, compact 36 px for dense places on desktop.

| Kind | Use |
|---|---|
| Light | The main action, one per screen or dialog |
| Gray | Other actions |
| Gray with red text | Deleting, cancelling an event |
| No background | "Cancel" in dialogs, minor actions |
| Round with an icon | Back, close, menu |

Fields: sunken, 44 px high, radius 12 px, border `#4A4A4A`.

- The label is always above the field; a placeholder is only an example. Search has an icon instead of a label.
- Focus is a blue border. An error is a red border with an icon and a text that says what to fix.
- A locked field is flat, with a lock icon and the reason.
- A switch acts at once, a checkbox is saved with a button, segments switch between two or three sections. "On" is blue.

Event card in the list: a separate raised card, all of it is a link.

- **Left:** a sunken date tile of a fixed width. One day `16 Jan`, a period `8 – 10 Jan`, across months two lines
  `30 Jan` / `2 Feb`. An event shorter than 24 hours counts as one day, even past midnight.
- **Middle:** name, then time with days of the week and the duration in days; the year only if it is not the current one.
  Dates are in the time zone of the user. Later the location is a line under the time.
- **Right:** status on top, number of participants at the bottom; on phones both go to a bottom row.
  Later overlapping round avatars stand next to the number.
- **Photo (0.2.0):** sharp, on the right, fading into the card. Without a photo the layout is the same.
- **Own participation** is a line under the time, an icon with a caption: a green check "Участвую", an amber hourglass
  "Жду решения". It is hidden in the lists of own events, where it would be the same on every card.
- Finished and cancelled events are muted.

The list API does not return the number of participants and own participation yet: a backend change for 0.1.0.

## 1. Agree the style

- **Status:** In progress
- **What:** palette, font, depth, buttons, fields, statuses and event card (done); spacing, navigation, complex components.

## 2. Agree the screens

- **Status:** Pending
- **What:** the list of screens of 0.1.0 and their content.

## 3. Documentation

- **Status:** Pending
- **What:** the agreed style and screens in `docs/ru/`.
