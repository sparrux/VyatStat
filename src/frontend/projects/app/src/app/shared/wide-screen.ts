import { BreakpointObserver } from '@angular/cdk/layout';
import { inject, Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';

// The same width as in styles/_breakpoints.scss
const WIDE = '(width >= 48rem)';

/** Whether the page has the desktop layout. Only for what styles cannot do, such as different elements on a phone. */
export function injectWideScreen(): Signal<boolean> {
  const observer = inject(BreakpointObserver);
  return toSignal(observer.observe(WIDE).pipe(map(({ matches }) => matches)), {
    initialValue: observer.isMatched(WIDE),
  });
}
