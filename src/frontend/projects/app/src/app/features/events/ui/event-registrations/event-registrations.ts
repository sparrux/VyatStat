import {
  afterNextRender,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  OnInit,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Avatar, Button, Row, Skeleton, Tab, Tabs } from '@vyat/ui';

import { EndOfList } from '../../../../shared/end-of-list';
import { Failure } from '../../../../shared/failure';
import { ActionResult } from '../../domain/action-result';
import { dateTime } from '../../domain/date-text';
import { LoadedList } from '../../domain/loaded-list';
import { Decision, outcomeText, PendingRegistration, ResolvedRegistration } from '../../domain/registrations';

/** The section "Заявки" of the menu "⋯": the applications that wait for a decision and the history. */
@Component({
  selector: 'app-event-registrations',
  imports: [Avatar, Button, EndOfList, Failure, Row, Skeleton, Tab, Tabs],
  templateUrl: './event-registrations.html',
  styleUrl: './event-registrations.scss',
})
export class EventRegistrations implements OnInit {
  /** `null` while the first ones are loading. */
  readonly pending = input.required<LoadedList<PendingRegistration> | null>();
  readonly history = input.required<LoadedList<ResolvedRegistration> | null>();
  readonly now = input.required<number>();
  /** The promise ends when the application has left the list. */
  readonly decide = input.required<(registration: PendingRegistration, decision: Decision) => Promise<ActionResult>>();

  readonly morePending = output();
  readonly moreHistory = output();

  protected readonly tab = signal<string | undefined>(undefined);
  /** The decisions that are being sent, by the application. */
  protected readonly deciding = signal<ReadonlyMap<string, Decision>>(new Map());
  protected readonly failure = signal<string | null>(null);

  protected readonly dateTime = dateTime;
  protected readonly outcomeText = outcomeText;

  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  ngOnInit(): void {
    // Only when the card opens: after the last decision the user stays where they are
    if (this.pending()?.total === 0) {
      this.tab.set('history');
    }
  }

  protected async choose(registration: PendingRegistration, decision: Decision): Promise<void> {
    if (this.deciding().has(registration.id)) {
      return;
    }
    this.deciding.update((all) => new Map(all).set(registration.id, decision));
    this.failure.set(null);
    const { failure } = await this.decide()(registration, decision);
    if (this.destroyRef.destroyed) {
      return;
    }
    // Another decision may have ended meanwhile
    this.failure.update((shown) => failure ?? shown);
    this.deciding.update((all) => new Map([...all].filter(([id]) => id !== registration.id)));
    afterNextRender(
      () => {
        // The button has disappeared together with the application and the focus
        if (document.activeElement === document.body) {
          this.list()?.nativeElement.focus({ preventScroll: true });
        }
      },
      { injector: this.injector },
    );
  }
}
