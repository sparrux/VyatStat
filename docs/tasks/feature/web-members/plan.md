# Plan

Issue: #35. The members of the selected event and the applications for it, on sample data. The behaviour is described
in [SCREENS](../../../ru/requirements/SCREENS.md).

## Significant decisions

- The roles of a member are applied by "Сохранить", not by every checkbox: the last role cannot be taken away, so
  replacing one role by another would need a fixed order of clicks.
- Removing a member asks for a confirmation. The user does not remove themselves here: there is "Покинуть".
- A role with rights that the user does not have is visible but locked, as on the server.
- On a desktop the list scrolls inside its card, on a phone together with the page. The next members load by themselves.
- The card "Добавить" stays open after adding, so several people can be added in a row.
- The history of applications goes from the new ones to the old ones, unlike the ones that wait for a decision.
- Opening and closing the registration and leaving are already done in #34.
- `SampleState` keeps the events and their people together: applying, leaving and changing own roles change both.
  #68 removes it.
- The API cannot give the history as one list and does not tell in the user search who is already a member: added to
  #66.

## Sample values

- `/events/rafting`: the creator; applications wait, there is a history, own roles and a long list of members.
- `/events/forest-camp`: an organizer; the role "Заместитель" is locked, the applications are only in the history.
- `/events/spring-camp`: a draft with the creator only; `/events/winter-hike`: a participant, nothing can be changed.
- `/events/orienteering`: after applying, the user is in the list at once.

## 1. Rules, sample data

- **Status:** Done

## 2. List of members, adding, roles, removing

- **Status:** Done

## 3. Applications and the badge on the menu

- **Status:** Done

## 4. Review, tests, documentation

- **Status:** Done
