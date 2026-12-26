import { inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  BehaviorSubject,
  distinctUntilChanged,
  EMPTY,
  filter,
  firstValueFrom,
  fromEvent,
  merge,
  Observable,
  switchMap,
  timer,
} from 'rxjs';

import { IdentityService } from '../../api';
import { refusalOf } from '../api-errors';

const CHECK_EVERY = 5000;

/** Whether the API answers. The interceptor tells about every request; a lost connection is checked again and again. */
@Injectable({ providedIn: 'root' })
export class Connection {
  private readonly identity = inject(IdentityService);
  private readonly state = new BehaviorSubject(false);

  readonly lost = toSignal(this.state, { requireSync: true });
  readonly checking = signal(false);

  constructor() {
    this.state
      .pipe(
        distinctUntilChanged(),
        switchMap((lost) =>
          lost
            ? merge(
                timer(CHECK_EVERY, CHECK_EVERY),
                fromEvent(window, 'online'),
                fromEvent(document, 'visibilitychange'),
              )
            : EMPTY,
        ),
        filter(() => document.visibilityState === 'visible'),
        takeUntilDestroyed(),
      )
      .subscribe(() => void this.check());
  }

  lose(): void {
    this.state.next(true);
  }

  restore(): void {
    this.state.next(false);
  }

  /** Resolves at once when the connection is there. */
  async restored(): Promise<void> {
    await firstValueFrom(this.state.pipe(filter((lost) => !lost)));
  }

  /**
   * Repeats a reading until the API answers: without its data there is nothing to show. An unexpected error of the
   * server looks like a lost connection too; a refusal is thrown.
   */
  async insist<T>(ask: () => Promise<T>): Promise<T> {
    for (;;) {
      try {
        return await ask();
      } catch (error) {
        const refusal = refusalOf(error);
        if (refusal && refusal.status < 500) {
          throw error;
        }
        this.lose();
        await this.restored();
      }
    }
  }

  /**
   * Reads what the page only shows; without the connection it waits. `undefined` after a refusal: the page finds its
   * cause in another way, from the session or from the event itself.
   */
  async read<T>(request: () => Observable<T>): Promise<T | undefined> {
    try {
      return await this.insist(() => firstValueFrom(request()));
    } catch (error) {
      // Throws again what is not about a request
      refusalOf(error);
      return undefined;
    }
  }

  /** Any answer restores the connection; this request is the cheapest one that a guest may send. */
  async check(): Promise<void> {
    if (this.checking()) {
      return;
    }
    this.checking.set(true);
    try {
      await firstValueFrom(this.identity.getAntiforgeryToken());
    } catch {
      // Still lost: the interceptor has seen it
    } finally {
      this.checking.set(false);
    }
  }
}
