import { DestroyRef, inject, signal, Signal } from '@angular/core';

const INTERVAL = 30_000;

/** The current moment for what changes by itself while the page is open. It is refreshed twice a minute. */
export function injectNow(): Signal<number> {
  const now = signal(Date.now());
  const timer = setInterval(() => {
    now.set(Date.now());
  }, INTERVAL);
  inject(DestroyRef).onDestroy(() => {
    clearInterval(timer);
  });
  return now.asReadonly();
}
