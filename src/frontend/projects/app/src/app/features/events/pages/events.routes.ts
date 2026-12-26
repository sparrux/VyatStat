import { CanDeactivateFn, Routes, UrlMatcher } from '@angular/router';

import { WorkspacePage } from './workspace-page';

/** `/` and `/events/<id>` are one route: the page stays the same when another event is selected. */
const workspace: UrlMatcher = (segments) => {
  if (segments.length === 0) {
    return { consumed: [] };
  }
  const [events, eventId] = segments;
  return segments.length === 2 && events.path === 'events' ? { consumed: segments, posParams: { eventId } } : null;
};

/** Asked also when only the event in the address changes. */
const leaveForm: CanDeactivateFn<WorkspacePage> = (page) => page.leaveForm();

export const eventsRoutes: Routes = [
  {
    matcher: workspace,
    title: 'Мероприятия — VyatStat',
    component: WorkspacePage,
    canDeactivate: [leaveForm],
  },
];
