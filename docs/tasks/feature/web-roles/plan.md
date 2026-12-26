# Plan

Issue: #36. The section "Роли и права" in the menu of an event, on sample data. The behaviour is described in
[SCREENS](../../../ru/requirements/SCREENS.md).

## Significant decisions

- The section is only for those who may manage the roles, and not in a finished event, although the server shows the
  roles to every member: the other items of the menu are actions too.
- What is not saved is lost on leaving a role. Asking about it is in the BACKLOG.
- A role opens as a page inside the section, so `vyat-bud` lets a section replace the heading and take "Назад" (`turn`).
- When the open section of `vyat-bud` disappears, for example with the right to manage the roles, the card returns to
  the list and keeps the focus.
- The name is compared with the names on the screen, so "Организатор" is taken too. The server knows this role as
  `Organizer`: to be considered in #68.

## Sample values

- `/events/rafting`: the creator, everything can be changed except the creator role.
- `/events/climbing`: the user has the role "Заместитель" with two rights, the others are locked; without the right to
  manage the roles the section disappears.
- `/events/forest-camp`: an organizer, there is no section.

## 1. Page inside a section of `vyat-bud`

- **Status:** Done

## 2. Rules, sample data, list and form of a role

- **Status:** Done

## 3. Review, tests, documentation

- **Status:** Done
