import { BarPart, FormEvent } from '../../domain/timeline/event-dates';
import { View } from '../../domain/timeline/view';

/** What the gestures change. Horizontal places are shares of the width: 0 is the left edge, 1 the right. */
export interface GestureTarget {
  view(): View;
  form(): FormEvent | null;
  offset(): number;
  stop(): void;
  move(view: View): void;
  scrollTo(offset: number): void;
  glide(speed: number): void;
  zoomBy(factor: number, share: number): void;
  /** Shows the moment `time` at the place `share` on another scale at once. */
  zoomAround(time: number, share: number, span: number): void;
  /** The bar was dragged by `delta` milliseconds; `form` is what it was before. */
  dragBar(form: FormEvent, part: BarPart, delta: number): void;
  /** The interval between two moments; `null` when the selection is over. */
  select(interval: readonly [number, number] | null): void;
  finishSelection(): void;
}

interface Point {
  /** A share of the width. */
  readonly x: number;
  /** Pixels. */
  readonly y: number;
}

type Gesture =
  | {
      readonly kind: 'pan';
      readonly from: Point;
      readonly view: View;
      readonly offset: number;
      last: { readonly x: number; readonly at: number; readonly speed: number };
    }
  | { readonly kind: 'pinch'; readonly distance: number; readonly span: number; readonly time: number }
  | { readonly kind: 'select'; readonly from: Point; readonly time: number }
  | { readonly kind: 'bar'; readonly from: Point; readonly part: BarPart; readonly form: FormEvent };

/** A smaller movement of the pointer is a click, in pixels. */
const CLICK = 5;
/** Fingers closer than this do not change the scale any more, in pixels. */
const MIN_DISTANCE = 20;
/** The pointer that stood still for longer, in milliseconds, does not throw the timeline. */
const PAUSE = 60;
const MIN_THROW = 0.0001;

const timeAt = ({ start, span }: View, x: number) => start + x * span;

/** Mouse, touch and wheel over the timeline: `axis` is the strip with the dates, `rows` are the tracks. */
export class TimelineGestures {
  private readonly listening = new AbortController();
  private readonly points = new Map<number, Point>();
  private gesture: Gesture | null = null;
  /** The pointer has moved, so its release is not a click. */
  private moved = false;

  constructor(
    private readonly area: HTMLElement,
    private readonly axis: HTMLElement,
    private readonly rows: HTMLElement,
    private readonly target: GestureTarget,
  ) {
    const { signal } = this.listening;
    axis.addEventListener('pointerdown', this.press, { signal });
    rows.addEventListener('pointerdown', this.press, { signal });
    area.addEventListener('wheel', this.turnWheel, { signal, passive: false });
    area.addEventListener('click', this.skipClickAfterDrag, { signal, capture: true });
    // A pointer may leave the timeline before it is captured
    document.addEventListener('pointermove', this.drag, { signal });
    document.addEventListener('pointerup', this.release, { signal });
    document.addEventListener('pointercancel', this.release, { signal });
    document.addEventListener('keydown', this.cancelSelection, { signal });
  }

  /** A gesture is going on: the timeline must not move by itself. */
  get active(): boolean {
    return this.gesture !== null;
  }

  destroy(): void {
    this.listening.abort();
  }

  private readonly press = (event: PointerEvent): void => {
    const pressed = event.target as Element;
    if (event.button !== 0 || pressed.closest('[data-no-drag]')) {
      return;
    }
    this.target.stop();
    this.moved = false;
    const point = this.pointOf(event);
    this.points.set(event.pointerId, point);

    if (this.points.size > 1) {
      this.target.select(null);
      this.startPinch();
      return;
    }
    if (event.currentTarget === this.axis) {
      this.axis.setPointerCapture(event.pointerId);
      this.gesture = { kind: 'select', from: point, time: timeAt(this.target.view(), point.x) };
      return;
    }
    const form = this.target.form();
    const part = pressed.closest<HTMLElement>('[data-bar-part]')?.dataset['barPart'] as BarPart | undefined;
    if (form && part) {
      this.rows.setPointerCapture(event.pointerId);
      this.gesture = { kind: 'bar', from: point, part, form };
      return;
    }
    this.startPan(point, event.timeStamp);
  };

  private readonly drag = (event: PointerEvent): void => {
    if (!this.gesture || !this.points.has(event.pointerId)) {
      return;
    }
    const point = this.pointOf(event);
    this.points.set(event.pointerId, point);

    if (this.gesture.kind === 'pinch') {
      this.pinch(this.gesture);
      return;
    }
    if (!this.moved) {
      const { from } = this.gesture;
      if (Math.hypot((point.x - from.x) * this.area.clientWidth, point.y - from.y) < CLICK) {
        return;
      }
      this.moved = true;
      if (this.gesture.kind === 'pan') {
        // Not earlier: a captured pointer would take the click from the event under it
        this.rows.setPointerCapture(event.pointerId);
      }
    }
    this.follow(this.gesture, point, event.timeStamp);
  };

  private follow(gesture: Exclude<Gesture, { kind: 'pinch' }>, point: Point, at: number): void {
    const { target } = this;
    const shift = point.x - gesture.from.x;
    switch (gesture.kind) {
      case 'pan': {
        const { start, span } = gesture.view;
        target.move({ span, start: start - shift * span });
        target.scrollTo(gesture.offset - (point.y - gesture.from.y));
        const { last } = gesture;
        if (at > last.at) {
          const speed = 0.7 * ((point.x - last.x) / (at - last.at)) + 0.3 * last.speed;
          gesture.last = { x: point.x, at, speed };
        }
        break;
      }
      case 'bar':
        target.dragBar(gesture.form, gesture.part, shift * target.view().span);
        break;
      case 'select':
        target.select([gesture.time, timeAt(target.view(), point.x)]);
        break;
    }
  }

  private readonly release = (event: PointerEvent): void => {
    if (!this.points.delete(event.pointerId) || !this.gesture) {
      return;
    }
    const { gesture } = this;
    this.gesture = null;
    const finished = event.type === 'pointerup' && this.moved;
    // The click comes right after the release
    setTimeout(() => {
      this.moved = this.gesture !== null && this.moved;
    });

    if (gesture.kind === 'pinch') {
      // The finger that stays on the screen goes on moving the timeline
      const left = [...this.points.values()].at(0);
      if (this.points.size > 1) {
        this.startPinch();
      } else if (left) {
        this.startPan(left, event.timeStamp);
      }
    } else if (gesture.kind === 'pan') {
      const { speed, at } = gesture.last;
      if (finished && event.timeStamp - at < PAUSE && Math.abs(speed) > MIN_THROW) {
        this.target.glide(speed);
      }
    } else if (gesture.kind === 'select') {
      if (finished) {
        this.target.finishSelection();
      }
      this.target.select(null);
    }
  };

  private readonly cancelSelection = (event: KeyboardEvent): void => {
    if (event.key === 'Escape' && this.gesture?.kind === 'select') {
      this.gesture = null;
      this.moved = false;
      this.points.clear();
      this.target.select(null);
    }
  };

  private readonly skipClickAfterDrag = (event: MouseEvent): void => {
    if (this.moved) {
      event.preventDefault();
      event.stopPropagation();
    }
  };

  private readonly turnWheel = (event: WheelEvent): void => {
    event.preventDefault();
    const unit = event.deltaMode === WheelEvent.DOM_DELTA_LINE ? 18 : 1;
    const [x, y] = [event.deltaX * unit, event.deltaY * unit];
    // With Shift a mouse wheel turns sideways; some browsers have already swapped the axes
    const sideways = event.shiftKey && !x ? y : x;

    if (!event.ctrlKey && (event.shiftKey || Math.abs(x) > Math.abs(y))) {
      const { start, span } = this.target.view();
      this.target.stop();
      this.target.move({ span, start: start + (sideways / this.area.clientWidth) * span });
      return;
    }
    // A pinch on a trackpad comes as a wheel with Ctrl and small steps
    const pace = event.ctrlKey && Math.abs(y) < 50 ? 0.012 : 0.0022;
    this.target.zoomBy(Math.exp(Math.min(240, Math.max(-240, y)) * pace), this.pointOf(event).x);
  };

  private startPan(from: Point, at: number): void {
    const view = this.target.view();
    this.gesture = { kind: 'pan', from, view, offset: this.target.offset(), last: { x: from.x, at, speed: 0 } };
  }

  private startPinch(): void {
    const { distance, x } = this.fingers();
    const view = this.target.view();
    this.moved = true;
    this.gesture = { kind: 'pinch', distance, span: view.span, time: timeAt(view, x) };
  }

  private pinch({ distance, span, time }: Extract<Gesture, { kind: 'pinch' }>): void {
    const fingers = this.fingers();
    this.target.zoomAround(time, fingers.x, (span * distance) / fingers.distance);
  }

  /** The distance between the first two fingers in pixels and the place between them. */
  private fingers(): { distance: number; x: number } {
    const fingers = [...this.points.values()];
    const [a, b] = [fingers.at(0), fingers.at(1)];
    if (!a || !b) {
      return { distance: MIN_DISTANCE, x: a?.x ?? 0 };
    }
    const distance = Math.hypot((a.x - b.x) * this.area.clientWidth, a.y - b.y);
    return { distance: Math.max(MIN_DISTANCE, distance), x: (a.x + b.x) / 2 };
  }

  private pointOf({ clientX, clientY }: MouseEvent): Point {
    const { left, width } = this.area.getBoundingClientRect();
    return { x: (clientX - left) / width, y: clientY };
  }
}
