import { computed, signal } from '@angular/core';

import { clamp, clampSpan, clampView, View, viewAround } from '../../domain/timeline/view';

/** What changes the view on every frame until it is finished. */
type Motion =
  /** To another place and scale, for the buttons. */
  | { readonly kind: 'flight'; readonly from: View; readonly to: View; readonly startedAt: number }
  /** To another scale while `time` stays in its place. The wheel and the slider move the target on the way. */
  | { readonly kind: 'zoom'; readonly span: number; readonly time: number; readonly share: number }
  /** By inertia after a quick drag; `speed` is a share of the width per millisecond. */
  | { readonly kind: 'glide'; readonly speed: number; readonly frameAt: number };

const FLIGHT_DURATION = 480;
/** The part of the way to the target scale that is passed in one frame. */
const ZOOM_PACE = 0.28;
const FRICTION = 0.992;
const MAX_FRAME = 40;
const MIN_SPEED = 0.00002;
const MAX_SPEED = 0.0025;

const calm = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const middle = ({ start, span }: View) => start + span / 2;

/** The visible part of the timeline and its smooth changes. */
export class TimelineMotion {
  private readonly current = signal<View>({ start: 0, span: 1 });
  private readonly motion = signal<Motion | null>(null);
  private frame = 0;

  readonly view = this.current.asReadonly();

  /** The scale at the end of the movement: the slider shows it at once and does not lag behind the finger. */
  readonly targetSpan = computed(() => {
    const motion = this.motion();
    return motion?.kind === 'zoom' ? motion.span : motion?.kind === 'flight' ? motion.to.span : this.current().span;
  });

  constructor(private readonly now: () => number) {}

  jump(view: View): void {
    this.stop();
    this.current.set(clampView(view, this.now()));
  }

  /** At once, for the fingers on the screen: they already move smoothly. */
  jumpAround(time: number, share: number, span: number): void {
    this.jump(viewAround(time, share, clampSpan(span)));
  }

  flyTo(time: number, span = this.targetSpan()): void {
    const to = clampView(viewAround(time, 0.5, clampSpan(span)), this.now());
    if (calm()) {
      this.jump(to);
      return;
    }
    this.start({ kind: 'flight', from: this.current(), to, startedAt: performance.now() });
  }

  /** `share` is the place that does not move: 0 is the left edge, 1 the right. */
  zoomTo(span: number, share = 0.5): void {
    const { start, span: currentSpan } = this.current();
    const time = start + share * currentSpan;
    const target = clampSpan(span);
    if (calm()) {
      this.jump(viewAround(time, share, target));
      return;
    }
    this.start({ kind: 'zoom', span: target, time, share });
  }

  zoomBy(factor: number, share = 0.5): void {
    this.zoomTo(this.targetSpan() * factor, share);
  }

  glide(speed: number): void {
    if (!calm()) {
      this.start({ kind: 'glide', speed: clamp(speed, -MAX_SPEED, MAX_SPEED), frameAt: performance.now() });
    }
  }

  stop(): void {
    cancelAnimationFrame(this.frame);
    this.frame = 0;
    this.motion.set(null);
  }

  private start(motion: Motion): void {
    this.motion.set(motion);
    this.frame ||= requestAnimationFrame(this.step);
  }

  private readonly step = (at: number): void => {
    const next = this.next(at);
    this.motion.set(next);
    this.frame = next ? requestAnimationFrame(this.step) : 0;
  };

  /** Moves the view and returns what is left to do. */
  private next(at: number): Motion | null {
    const motion = this.motion();
    const view = this.current();
    switch (motion?.kind) {
      case 'flight': {
        const { from, to } = motion;
        // The first frame may be earlier than the moment of the start
        const passed = clamp((at - motion.startedAt) / FLIGHT_DURATION, 0, 1);
        const eased = 1 - (1 - passed) ** 3;
        const span = from.span * (to.span / from.span) ** eased;
        // While the scale changes, the place follows it: otherwise a far target flies past
        const share = Math.abs(to.span / from.span - 1) < 0.01 ? eased : (span - from.span) / (to.span - from.span);
        this.show(viewAround(middle(from) + (middle(to) - middle(from)) * share, 0.5, span));
        return passed < 1 ? motion : null;
      }
      case 'zoom': {
        const ratio = motion.span / view.span;
        const done = Math.abs(Math.log(ratio)) < 0.002;
        this.show(viewAround(motion.time, motion.share, done ? motion.span : view.span * ratio ** ZOOM_PACE));
        return done ? null : motion;
      }
      case 'glide': {
        const duration = clamp(at - motion.frameAt, 0, MAX_FRAME);
        this.show({ span: view.span, start: view.start - motion.speed * duration * view.span });
        const speed = motion.speed * FRICTION ** duration;
        return Math.abs(speed) > MIN_SPEED ? { ...motion, speed, frameAt: at } : null;
      }
      default:
        return null;
    }
  }

  private show(view: View): void {
    this.current.set(clampView(view, this.now()));
  }
}
