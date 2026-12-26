import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { exhaustMap, filter, fromEvent, interval, merge } from 'rxjs';

export const UPDATE_EVERY = 60_000;

/**
 * Reads the data of a page again once a minute and when the user returns to the tab. A hidden tab asks for nothing.
 * While an update is going on, for example waits for the connection, the next one does not start.
 */
export function injectUpdates(update: () => Promise<void>): void {
  merge(interval(UPDATE_EVERY), fromEvent(document, 'visibilitychange'))
    .pipe(
      filter(() => document.visibilityState === 'visible'),
      exhaustMap(update),
      takeUntilDestroyed(),
    )
    .subscribe();
}
