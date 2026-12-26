import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Button, Icon, Slider, Spinner } from '@vyat/ui';

import { dateTimeRange, dayRange, daysText } from '../../domain/date-text';
import { EventItem, Neighbours, statusNames } from '../../domain/event-item';
import { DAY, TimeRange, YEAR } from '../../domain/time';
import { axisOf, levelOf } from '../../domain/timeline/axis';
import {
  BarPart,
  datesFor,
  dragged,
  FormEvent,
  intervalBetween,
  intervalText,
  suggestedDates,
} from '../../domain/timeline/event-dates';
import { BAR, EventGroup, groupingScale, groupsOf, tracksOf } from '../../domain/timeline/tracks';
import { clamp, MIN_SPAN, rangeOf, spanOf, View, zoomOf } from '../../domain/timeline/view';
import { TimelineBar } from './timeline-bar';
import { GestureTarget, TimelineGestures } from './timeline-gestures';
import { TimelineMotion } from './timeline-motion';

/** Something drawn in the rows: an event, a group of them or the event of the form. */
interface Block {
  readonly key: string;
  readonly events: EventGroup;
  readonly x: number;
  readonly width: number;
  readonly row: number;
  readonly label: string;
  /** Nothing here is found by the search. */
  readonly faded: boolean;
}

// Pixels
const ROW = 44;
const ROWS_PADDING = 10;
/** Blocks are drawn a little beyond the edges, so their marks and shadows do not appear suddenly. */
const OVERSCAN = 60;
/** An event is out of sight when less than this is visible. */
const SIGHT = 20;
const NARROW = 600;

const FIRST_SPAN = { narrow: 21 * DAY, wide: 45 * DAY };
const ZOOM_STEP = 0.55;
/** How often a moving timeline tells which range it shows, in milliseconds. */
const RANGE_INTERVAL = 150;

const timesOf = ({ startsAt, endsAt }: Pick<EventItem, 'startsAt' | 'endsAt'>): TimeRange => ({
  from: startsAt,
  to: endsAt,
});

/**
 * A continuous timeline of events: the scale changes the details, not the page. It draws what it is given and tells the
 * page which range is visible.
 */
@Component({
  selector: 'app-timeline',
  imports: [Button, Icon, Slider, Spinner, TimelineBar],
  templateUrl: './timeline.html',
  styleUrl: './timeline.scss',
})
export class Timeline implements GestureTarget {
  readonly events = input.required<readonly EventItem[]>();
  readonly now = input.required<number>();
  /** The event shown under the timeline. A draft is not among `events`, but it is visible while it is selected. */
  readonly selected = input<EventItem | null>(null);
  /** The event that is open in the form. Dragging its bar changes the dates. */
  readonly form = model<FormEvent | null>(null);
  /** The ids of what the search has found: other events fade. `null` when nothing is being looked for. */
  readonly found = input<ReadonlySet<string> | null>(null);
  readonly loading = input(false);
  /** The closest events when there is nothing in the visible range. */
  readonly neighbours = input<Neighbours | null>(null);

  readonly eventSelect = output<EventItem>();
  /** A new event is wanted, with these dates. */
  readonly create = output<TimeRange>();
  readonly rangeChange = output<TimeRange>();

  private readonly area = viewChild.required<ElementRef<HTMLElement>>('area');
  private readonly strip = viewChild.required<ElementRef<HTMLElement>>('strip');
  private readonly rows = viewChild.required<ElementRef<HTMLElement>>('rows');

  private readonly motion = new TimelineMotion(() => untracked(this.now));
  private gestures?: TimelineGestures;

  private readonly size = signal({ width: 0, rowsHeight: 0 });
  private readonly width = computed(() => this.size().width);
  /** Until the width is known there is nothing to draw. */
  private readonly measured = computed(() => this.width() > 0);
  private readonly wantedOffset = signal(0);

  readonly view = this.motion.view;
  protected readonly level = computed(() => levelOf(this.view().span));
  protected readonly axis = computed(() => (this.measured() ? axisOf(this.view(), this.width()) : null));

  /** The first row belongs to the event of the form or to the selected draft; the other tracks move down. */
  private readonly pinned = computed<EventItem | null>(() => {
    const form = this.form();
    const selected = this.selected();
    if (!form) {
      return selected?.status === 'draft' ? selected : null;
    }
    const { name, startsAt, endsAt } = form;
    const id = form.eventId ?? '';
    return { id, name, startsAt, endsAt, status: 'draft', isPrivate: false, participates: false };
  });

  protected readonly barMoves = computed(() => this.form() !== null && !this.form()?.locked);

  private readonly tracks = computed(() => {
    const pinnedId = this.pinned()?.id;
    return tracksOf(this.events().filter(({ id }) => id !== pinnedId));
  });
  private readonly scale = computed(() => groupingScale(this.view().span / Math.max(1, this.width())));
  private readonly groups = computed(() => this.tracks().map((track) => groupsOf(track, this.scale())));

  protected readonly pinnedBlock = computed(() => {
    const event = this.pinned();
    return event && this.measured() ? this.blockOf([event], 0) : null;
  });
  protected readonly blocks = computed(() => {
    if (!this.measured()) {
      return [];
    }
    const firstRow = this.pinned() ? 1 : 0;
    return this.groups()
      .flatMap((groups, track) => groups.map((group) => this.blockOf(group, track + firstRow)))
      .filter(({ x, width }) => x + width > -OVERSCAN && x < this.width() + OVERSCAN)
      .sort((a, b) => a.events[0].startsAt - b.events[0].startsAt);
  });
  private readonly visibleBlocks = computed(() => {
    const pinned = this.pinnedBlock();
    return [...(pinned ? [pinned] : []), ...this.blocks()].filter(({ x, width }) => x + width > 0 && x < this.width());
  });

  private readonly maxOffset = computed(() => {
    const rows = Math.max(0, ...this.visibleBlocks().map(({ row }) => row + 1));
    return Math.max(0, 2 * ROWS_PADDING + rows * ROW - this.size().rowsHeight);
  });
  /** How far the tracks are scrolled down. */
  readonly offset = computed(() => clamp(this.wantedOffset(), 0, this.maxOffset()));
  /** With nothing to scroll inside, a vertical movement of a finger scrolls the page. */
  protected readonly ownsTouch = computed(() => this.maxOffset() > 0 || this.form() !== null);
  protected readonly below = computed(() => {
    const bottom = this.offset() + this.size().rowsHeight;
    return this.visibleBlocks()
      .filter(({ row }) => ROWS_PADDING + row * ROW + BAR / 2 > bottom)
      .reduce((count, { events }) => count + events.length, 0);
  });

  protected readonly empty = computed(() =>
    this.measured() && !this.loading() && this.visibleBlocks().length === 0 ? this.neighbours() : null,
  );

  protected readonly nowX = computed(() => {
    const x = this.xOf(this.now());
    return this.measured() && x >= 0 && x <= this.width() ? x : null;
  });
  protected readonly period = computed(() => {
    if (!this.measured()) {
      return '';
    }
    const { from, to } = rangeOf(this.view());
    const year = (time: number) => String(new Date(time).getFullYear());
    return to - from > YEAR ? `${year(from)} – ${year(to)}` : dayRange({ from, to }, this.now(), 'short');
  });
  protected readonly zoom = computed(() => zoomOf(this.motion.targetSpan()));
  protected readonly zoomText = computed(() => `Видно ${daysText(this.motion.targetSpan())}`);

  private readonly interval = signal<readonly [number, number] | null>(null);
  protected readonly selection = computed(() => {
    const interval = this.interval();
    if (!interval) {
      return null;
    }
    const range = intervalBetween(...interval, this.level());
    const x = this.xOf(range.from);
    return { x, width: this.xOf(range.to) - x, text: intervalText(range, this.level(), this.now()) };
  });

  private lastRange?: TimeRange;
  private rangeTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    const destroyRef = inject(DestroyRef);

    afterNextRender(() => {
      const [area, strip, rows] = [this.area(), this.strip(), this.rows()].map(({ nativeElement }) => nativeElement);
      this.gestures = new TimelineGestures(area, strip, rows, this);
      const observer = new ResizeObserver(() => {
        this.size.set({ width: area.clientWidth, rowsHeight: rows.clientHeight });
      });
      observer.observe(area);
      observer.observe(rows);
      destroyRef.onDestroy(() => {
        observer.disconnect();
        this.gestures?.destroy();
      });
    });
    destroyRef.onDestroy(() => {
      this.motion.stop();
      clearTimeout(this.rangeTimer);
    });

    this.revealWhatIsOpen();
    effect(() => {
      this.view();
      if (this.measured()) {
        this.announceRange();
      }
    });
  }

  /** Moves the timeline to the event if it is out of sight. */
  reveal(event: Pick<EventItem, 'startsAt' | 'endsAt'>): void {
    if (!this.isInSight(event)) {
      this.motion.flyTo(event.startsAt + this.view().span * 0.2);
    }
  }

  // The target of the gestures

  stop(): void {
    this.motion.stop();
  }

  move(view: View): void {
    this.motion.jump(view);
  }

  scrollTo(offset: number): void {
    this.wantedOffset.set(clamp(offset, 0, this.maxOffset()));
  }

  glide(speed: number): void {
    this.motion.glide(speed);
  }

  zoomBy(factor: number, share: number): void {
    this.motion.zoomBy(factor, share);
  }

  zoomAround(time: number, share: number, span: number): void {
    this.motion.jumpAround(time, share, span);
  }

  dragBar(form: FormEvent, part: BarPart, delta: number): void {
    this.form.set(dragged(form, part, delta, this.level()));
  }

  select(interval: readonly [number, number] | null): void {
    this.interval.set(interval);
  }

  finishSelection(): void {
    const interval = this.interval();
    if (interval) {
      const level = this.level();
      this.create.emit(datesFor(intervalBetween(...interval, level), level));
    }
  }

  // The buttons

  protected createEvent(): void {
    const form = this.form();
    if (form?.eventId === null) {
      // It is already open: its dates stay
      this.goTo(form.startsAt);
      return;
    }
    const { start, span } = this.view();
    this.create.emit(suggestedDates(start + span / 2, this.now()));
  }

  protected goTo(time: number): void {
    this.motion.flyTo(time);
  }

  protected goToDate(field: HTMLInputElement): void {
    const [year, month, day] = field.value.split('-').map(Number);
    if (year && month && day) {
      this.goTo(new Date(year, month - 1, day, 12).getTime());
    }
  }

  protected openCalendar(field: HTMLInputElement): void {
    const { start, span } = this.view();
    const date = new Date(start + span / 2);
    const digits = (value: number, length: number) => String(value).padStart(length, '0');
    field.value = [digits(date.getFullYear(), 4), digits(date.getMonth() + 1, 2), digits(date.getDate(), 2)].join('-');
    field.showPicker();
  }

  protected zoomIn(): void {
    this.motion.zoomBy(ZOOM_STEP);
  }

  protected zoomOut(): void {
    this.motion.zoomBy(1 / ZOOM_STEP);
  }

  protected setZoom(value: string): void {
    this.motion.zoomTo(spanOf(Number(value)));
  }

  protected showBelow(): void {
    this.wantedOffset.set(this.maxOffset());
  }

  protected open({ events }: Block): void {
    const [first] = events;
    const last = events.at(-1) ?? first;
    if (events.length === 1) {
      this.eventSelect.emit(first);
    } else if (this.view().span > MIN_SPAN * 1.01) {
      this.motion.flyTo((first.startsAt + last.startsAt) / 2, (last.startsAt - first.startsAt) / 0.6);
      // The group is about to disappear together with its focus
      this.area().nativeElement.focus({ preventScroll: true });
    } else {
      // There is no closer scale: the events are selected in turn
      const current = events.findIndex(({ id }) => id === this.selected()?.id);
      this.eventSelect.emit(events[(current + 1) % events.length] ?? first);
    }
  }

  protected pressKey(event: KeyboardEvent): void {
    if (event.ctrlKey || event.metaKey || event.altKey) {
      return;
    }
    const { start, span } = this.view();
    const middle = start + span / 2;
    switch (event.key) {
      case 'ArrowLeft':
        this.goTo(middle - span / 4);
        break;
      case 'ArrowRight':
        this.goTo(middle + span / 4);
        break;
      case '+':
      case '=':
        this.zoomIn();
        break;
      case '-':
        this.zoomOut();
        break;
      case 'Home':
        this.goTo(this.now());
        break;
      default:
        return;
    }
    event.preventDefault();
  }

  protected isSelected({ events }: Block): boolean {
    return !this.form() && events.some(({ id }) => id === this.selected()?.id);
  }

  /** The place of a block inside the rows. */
  protected placeOf({ x, row }: Block): string {
    return `translate(${String(x)}px, ${String(ROWS_PADDING + row * ROW - this.offset())}px)`;
  }

  private xOf(time: number): number {
    const { start, span } = this.view();
    return ((time - start) / span) * this.width();
  }

  private blockOf(events: EventGroup, row: number): Block {
    const [first] = events;
    const last = events.at(-1) ?? first;
    const x = this.xOf(first.startsAt);
    const found = this.found();
    const foundCount = events.filter(({ id }) => found?.has(id)).length;
    return {
      key: events.length === 1 ? first.id : `${first.id} – ${last.id}`,
      events,
      x,
      width: Math.max(BAR, this.xOf(last.endsAt) - x),
      row,
      label: [
        events.length === 1 ? this.labelOf(first) : `Мероприятий рядом: ${String(events.length)}`,
        foundCount > 0 && (events.length === 1 ? 'Найдено' : `Найдено: ${String(foundCount)}`),
      ]
        .filter(Boolean)
        .join(', '),
      faded: !!found && foundCount === 0 && !events.some(({ id }) => id === this.selected()?.id),
    };
  }

  private labelOf(event: EventItem): string {
    const { name, status, participates, isPrivate } = event;
    return [
      name,
      dateTimeRange(timesOf(event), this.now()),
      statusNames[status],
      participates && 'Вы участвуете',
      isPrivate && 'Закрытое',
    ]
      .filter(Boolean)
      .join(', ');
  }

  /**
   * Moves the timeline to the event that has just been selected or opened in the form, only if it is out of sight.
   * The same event with new data does not move it, otherwise a refresh would return the user from where they are.
   */
  private revealWhatIsOpen(): void {
    const opened = computed(() => {
      const form = this.form();
      return form ? `form ${String(form.startsAt)} ${String(form.endsAt)}` : (this.selected()?.id ?? '');
    });
    const formIsOpen = computed(() => this.form() !== null);
    let first = true;

    effect(() => {
      opened();
      if (!this.measured() || this.gestures?.active) {
        return;
      }
      untracked(() => {
        const event = this.form() ?? this.selected();
        if (first) {
          const span = this.width() < NARROW ? FIRST_SPAN.narrow : FIRST_SPAN.wide;
          this.motion.jump({ span, start: this.now() - span * 0.4 });
        }
        if (event && !first) {
          this.reveal(event);
        } else if (event && !this.isInSight(event)) {
          const { span } = this.view();
          this.motion.jump({ span, start: event.startsAt - span * 0.3 });
        }
        first = false;
      });
    });
    effect(() => {
      if (formIsOpen()) {
        this.wantedOffset.set(0);
      }
    });
  }

  private isInSight({ startsAt, endsAt }: Pick<EventItem, 'startsAt' | 'endsAt'>): boolean {
    const x = this.xOf(startsAt);
    return Math.max(x + BAR, this.xOf(endsAt)) >= SIGHT && x <= this.width() - SIGHT;
  }

  /** Not on every frame, but during a long movement too: the events are loaded on the way. */
  private announceRange(): void {
    this.rangeTimer ??= setTimeout(() => {
      this.rangeTimer = undefined;
      const range = rangeOf(this.view());
      if (range.from !== this.lastRange?.from || range.to !== this.lastRange.to) {
        this.lastRange = range;
        this.rangeChange.emit(range);
      }
    }, RANGE_INTERVAL);
  }
}
