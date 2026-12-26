# Plan

Issue: #65. The timeline of the workspace on sample data. The behaviour is described in
[SCREENS](../../../ru/requirements/SCREENS.md) and was checked on the
[prototype](../ui-design/timeline-prototype.html).

## Significant decisions

- The form is #34. Until then "Создать" and a selected interval open a temporary card with the dates and "Отмена", so
  the interval and the dragging of the bar already work.
- The buttons "+" and "−" are on a phone too: the scale can be changed with one hand. Only the slider is for a desktop.
- The timeline belongs to the feature `events`, not to `@vyat/ui`. All calculations are plain TypeScript in
  `domain/timeline`, the component only draws them and handles the gestures.
- The events are loaded by whole calendar years, so moving inside a loaded year asks for nothing. #68 replaces the
  sample source behind `EventCalendar`.
- The gestures are checked by stories in a real browser: the timeline has its own section in Storybook.
- A group that cannot be split even at the closest scale selects its events in turn.

## Sample values

`/events/spring-camp` is a draft: it opens only by the link and stands in the first row. There are no events after about
five months from now, so a far date shows the empty range.

## 1. Calculations, sample data, component

- **Status:** Done

## 2. Review, tests, documentation

- **Status:** Done
