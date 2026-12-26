# Plan

Issue: #66. The data that the pages of the workspace need and the API did not return. The behaviour is described in
[SCREENS](../../../ru/requirements/SCREENS.md).

## Significant decisions

- The search for new members is a list of the event, `GET /api/events/{eventId}/candidates`: only the module Events knows
  who is a member, and only Identity knows the nicknames. Events asks Identity through `IUserDirectory`, so the page
  needs one request. Only those who may add members can use it.
- `GET /api/users` stays, although the pages do not need it any more.
- The filter `status` of the applications is replaced by `isResolved`: the pages have two lists, the pending ones and
  the history, and each has its own order.
- The members are sorted by their highest role in SQL, otherwise the pages of the list would be sorted only inside.
- The rest needs no changes in the API. The nearest event of the user is the first suitable one of `involvement=member`
  from now on; the neighbours of an empty range are lists with one item before and after it.

## 1. Event list, creator, members, applications, candidates

- **Status:** Done

## 2. Review, tests, documentation

- **Status:** Done
