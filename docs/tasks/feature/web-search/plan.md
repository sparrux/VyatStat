# Plan

Issue: #37. The search of the workspace that expands into the list of events, on sample data. The behaviour is described
in [SCREENS](../../../ru/requirements/SCREENS.md) and [USE_CASES](../../../ru/requirements/USE_CASES.md).

## Significant decisions

- The field itself grows into a card over the page: nothing moves, and on a desktop the right part of the timeline stays
  visible. It is the same input before and after, so the focus and the keyboard of a phone are not touched.
- A choice or a click outside closes the list, but the conditions stay and the timeline keeps showing what is found. The
  cross in the field resets everything, also when only the filters are set.
- The sorting and the dates are behind a button with a mark, so the list gets more space on a phone.
- An event that is not found loses its relief and its fill but keeps the contrast of its text. Opacity would make the
  names unreadable.
- The timeline gets the ids of everything found, not only of the loaded pages. In #68 they have to come from the same
  query for the years that the timeline shows.

## 1. Conditions and sample data

- **Status:** Done

## 2. Card with the list, the timeline

- **Status:** Done

## 3. Review, tests, documentation

- **Status:** Done
