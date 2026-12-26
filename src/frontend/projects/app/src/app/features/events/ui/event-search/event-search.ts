import {
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import {
  Avatar,
  Button,
  DateRange,
  Field,
  Icon,
  Option,
  Row,
  SearchInput,
  Segmented,
  Select,
  Skeleton,
} from '@vyat/ui';

import { EndOfList } from '../../../../shared/end-of-list';
import { TYPING_PAUSE } from '../../../../shared/typing-pause';
import { counted, dateTimeRange } from '../../domain/date-text';
import {
  conditionsText,
  datesAreValid,
  EventOrder,
  FoundEvent,
  hasOwnSettings,
  Involvement,
  involvementNames,
  isNarrowed,
  noConditions,
  orderNames,
  SearchConditions,
} from '../../domain/event-search';
import { LoadedList } from '../../domain/loaded-list';
import { EventStatusBadge } from '../event-status-badge';

const optionsOf = <T extends string>(names: Readonly<Record<T, string>>): readonly Option<T>[] =>
  (Object.keys(names) as T[]).map((value) => ({ value, label: names[value] }));

/**
 * The field "Поиск" that grows into a card with the list of events. The input stays the same element, so the card never
 * takes the focus from it. The conditions stay when the card is closed.
 */
@Component({
  selector: 'app-event-search',
  imports: [
    ...[Avatar, Button, DateRange, Field, Icon, Row, SearchInput, Segmented, Select, Skeleton],
    ...[EndOfList, EventStatusBadge],
  ],
  templateUrl: './event-search.html',
  styleUrl: './event-search.scss',
  host: {
    role: 'search',
    'aria-label': 'Поиск мероприятий',
    '(keydown.escape)': 'pressEscape($event)',
    '(focusout)': 'leave($event.relatedTarget)',
    '(document:pointerdown)': 'leave($event.target)',
  },
})
export class EventSearch {
  /** `null` until the first answer. */
  readonly events = input.required<LoadedList<FoundEvent> | null>();
  readonly now = input.required<number>();
  /** The event that is open on the page. */
  readonly selectedId = input<string>();

  /** Whether the card with the list is open. */
  readonly opened = model(false);

  /** Also when the list opens for the first time, without conditions: then every event is shown. */
  readonly searched = output<SearchConditions>();
  readonly more = output();
  readonly chosen = output<FoundEvent>();

  protected readonly settingsOpened = signal(false);
  protected readonly conditions = signal(noConditions);

  protected readonly involvements = optionsOf<Involvement>(involvementNames);
  protected readonly orders = optionsOf<EventOrder>(orderNames);
  protected readonly hasOwnSettings = computed(() => hasOwnSettings(this.conditions()));
  protected readonly clearable = computed(() => isNarrowed(this.conditions()) || this.hasOwnSettings());
  /** The closed field tells about the conditions that are not visible any more. */
  protected readonly placeholder = computed(
    () => (!this.opened() && conditionsText(this.conditions(), this.now())) || 'Поиск',
  );

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly surface = viewChild.required<ElementRef<HTMLElement>>('surface');

  private readonly list = viewChild<ElementRef<HTMLElement>>('list');

  private timer?: ReturnType<typeof setTimeout>;
  private asked = false;
  /** The field gets the focus after its cross, but a closed list stays closed. */
  private staysClosed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.timer);
    });
  }

  protected open(): void {
    this.opened.set(true);
    if (!this.asked) {
      this.search();
    }
  }

  protected close(): void {
    this.opened.set(false);
    this.settingsOpened.set(false);
  }

  /** The focus goes to the card: in the field it would open the keyboard of a phone. */
  protected collapse(): void {
    this.surface().nativeElement.focus({ preventScroll: true });
    this.close();
  }

  protected onFieldFocus(): void {
    if (this.staysClosed) {
      this.surface().nativeElement.focus({ preventScroll: true });
    } else {
      this.open();
    }
  }

  protected isField(target: EventTarget | null): boolean {
    return target instanceof HTMLInputElement;
  }

  protected type(text: string): void {
    this.change({ text }, TYPING_PAUSE);
  }

  /** A date is typed in parts too. */
  protected setDates(dates: Partial<Pick<SearchConditions, 'from' | 'to'>>): void {
    this.change(dates, TYPING_PAUSE);
  }

  protected change(changes: Partial<SearchConditions>, delay = 0): void {
    this.conditions.update((conditions) => ({ ...conditions, ...changes }));
    clearTimeout(this.timer);
    if (delay) {
      this.timer = setTimeout(() => {
        this.search();
      }, delay);
    } else {
      this.search();
    }
  }

  protected clear(): void {
    this.staysClosed = !this.opened();
    // The field may already have the focus: then it does not get it again
    queueMicrotask(() => {
      this.staysClosed = false;
    });
    this.change(noConditions);
  }

  protected choose(event: FoundEvent): void {
    this.collapse();
    this.chosen.emit(event);
  }

  protected datesOf({ startsAt, endsAt }: FoundEvent): string {
    return dateTimeRange({ from: startsAt, to: endsAt }, this.now());
  }

  protected membersOf({ memberCount }: FoundEvent): string {
    return counted(memberCount, 'участник', 'участника', 'участников');
  }

  protected pressEscape(event: Event): void {
    // The list of the sorting closes by itself
    if ((event.target as Element).matches('[role="combobox"][aria-expanded="true"]')) {
      return;
    }
    // Otherwise the browser clears the field
    event.preventDefault();
    if (this.opened()) {
      if (!(event.target instanceof HTMLInputElement && event.target.type === 'search')) {
        this.surface().nativeElement.focus({ preventScroll: true });
      }
      this.close();
    }
  }

  /** The user has gone to another part of the page. The list of the sorting is over the card, not outside. */
  protected leave(target: EventTarget | null): void {
    if (
      this.opened() &&
      target instanceof Element &&
      !this.host.contains(target) &&
      !target.closest('.cdk-overlay-container')
    ) {
      this.close();
    }
  }

  private search(): void {
    clearTimeout(this.timer);
    if (datesAreValid(this.conditions())) {
      this.asked = true;
      // Another list is read from its beginning
      const list = this.list()?.nativeElement;
      if (list) {
        list.scrollTop = 0;
      }
      this.searched.emit(this.conditions());
    }
  }
}
