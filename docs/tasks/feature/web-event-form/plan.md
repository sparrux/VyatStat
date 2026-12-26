# Plan

Issue: #34. The information about the selected event, its actions and the form, on sample data. The behaviour is
described in [SCREENS](../../../ru/requirements/SCREENS.md).

## Significant decisions

- Everything behind the main button and the "⋯" menu is here, also opening and closing the registration, applying and
  leaving. #35 keeps the list of members, the card with applications and the badge on the menu.
- The menu does not repeat the main button: it only closes the registration, the main button opens it.
- On a desktop the form of an existing event takes the place of the information and the members stay on the right; the
  form of a new event takes the whole width.
- The times in the form are the times at the place of the event. Another time zone keeps the typed hours and moves the
  bar on the timeline. When the clocks of the user differ, their time is under the field.
- An interval selected while a new event is open only changes its dates.
- "Back" stopped by an unsaved form keeps the history of the browser: the router restores it by the computed position.
- The API does not return the creator of an event: added to #66.

## Sample values

- `/events/topography`: a guest may apply; `/events/orienteering`: the application is approved at once;
  `/events/equipment`: the registration is closed.
- `/events/first-aid`: the application waits; `/events/ropes`: it was rejected; `/events/ice-climbing`: the event is
  cancelled.
- `/events/winter-hike`: a participant, the time zone of Yekaterinburg.
- `/events/meeting`: the creator; `/events/forest-camp`: an organizer of an ongoing event, only the description can be
  changed.
- `/events/spring-camp`: a draft; `/events/late-draft`: a draft that cannot be published, its start is in the past.

## 1. Rules, time zones, sample data

- **Status:** Done

## 2. Information, main button, menu

- **Status:** Done

## 3. Form and its connection with the timeline

- **Status:** Done

## 4. Review, tests, documentation

- **Status:** Done
