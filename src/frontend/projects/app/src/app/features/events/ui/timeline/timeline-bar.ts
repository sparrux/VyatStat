import { Component, computed, input } from '@angular/core';
import { Icon } from '@vyat/ui';

import { EventStatus } from '../../domain/event-item';

/** A narrower bar is a circle with the first letter of the name, in pixels. */
const NAME_WIDTH = 72;
const ICONS_WIDTH = 130;

/** The look of one event on the timeline. The element itself is a button, or the bar of the form that can be dragged. */
@Component({
  selector: '[appTimelineBar]',
  imports: [Icon],
  templateUrl: './timeline-bar.html',
  styleUrl: './timeline-bar.scss',
  host: {
    '[class]': 'status()',
    '[class.selected]': 'selected()',
    '[class.editable]': 'editable()',
  },
})
export class TimelineBar {
  readonly name = input.required<string>();
  readonly status = input.required<EventStatus>();
  readonly participates = input(false);
  readonly isPrivate = input(false);
  readonly selected = input(false);
  /** The event is open in the form: the bar has edges to pull. */
  readonly editable = input(false);
  /** Pixels from the left edge of the timeline, negative when the event started earlier. */
  readonly x = input.required<number>();
  readonly width = input.required<number>();

  protected readonly letter = computed(() => Array.from(this.name().trim())[0]?.toUpperCase() ?? '?');
  protected readonly named = computed(() => this.width() >= NAME_WIDTH);
  /** Keeps the name in sight while the start of the event is behind the edge. */
  protected readonly indent = computed(() => Math.min(Math.max(-this.x(), 0), this.width() - NAME_WIDTH));
  protected readonly iconsFit = computed(() => this.width() - this.indent() >= ICONS_WIDTH);
}
