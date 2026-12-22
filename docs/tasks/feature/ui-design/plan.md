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

## 1. Agree the style

- **Status:** In progress
- **What:** palette (done), font and spacing, depth, buttons, fields, statuses, event card, navigation, complex components.

## 2. Agree the screens

- **Status:** Pending
- **What:** the list of screens of 0.1.0 and their content.

## 3. Documentation

- **Status:** Pending
- **What:** the agreed style and screens in `docs/ru/`.
