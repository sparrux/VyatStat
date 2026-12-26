import { NgTemplateOutlet } from '@angular/common';
import { afterNextRender, Component, computed, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { Button, Card, EmptyState, SearchInput, Tab, Tabs } from '@vyat/ui';

import { injectNow } from '../../../shared/now';
import { injectWideScreen } from '../../../shared/wide-screen';
import { EventCalendar } from '../data-access/event-calendar';
import { dateTimeRange } from '../domain/date-text';
import { EventItem } from '../domain/event-item';
import { TimeRange } from '../domain/time';
import { EventForm, suggestedDates } from '../domain/timeline/event-dates';
import { Timeline } from '../ui/timeline/timeline';

/** The main page: search, the timeline and the selected event. Its other blocks are placeholders until their tasks. */
@Component({
  selector: 'app-workspace-page',
  imports: [Button, Card, EmptyState, NgTemplateOutlet, SearchInput, Tab, Tabs, Timeline],
  templateUrl: './workspace-page.html',
  styleUrl: './workspace-page.scss',
})
export class WorkspacePage {
  /** From the address `/events/<id>`. */
  readonly eventId = input<string>();

  private readonly router = inject(Router);
  protected readonly calendar = inject(EventCalendar);

  protected readonly now = injectNow();
  protected readonly wide = injectWideScreen();

  /** Chosen once: the page does not switch to another event by itself when this one ends. */
  private readonly nearest = this.calendar.nearest(this.now());
  protected readonly event = computed(() => {
    const id = this.eventId();
    return id === undefined ? this.nearest : this.calendar.find(id);
  });
  protected readonly dates = computed(() => {
    const event = this.form() ?? this.event();
    return event ? dateTimeRange({ from: event.startsAt, to: event.endsAt }, this.now()) : '';
  });

  /** The new event. Its card is temporary: #34 puts the form here. */
  protected readonly form = signal<EventForm | null>(null);

  private readonly information = viewChild<unknown, ElementRef<HTMLElement>>('information', { read: ElementRef });

  constructor() {
    // Only for a page opened by the link of an event: a later selection does not move the page
    afterNextRender(() => {
      if (this.eventId() !== undefined && !this.wide()) {
        this.information()?.nativeElement.scrollIntoView();
      }
    });
  }

  protected select({ id }: EventItem): void {
    this.form.set(null);
    void this.router.navigate(['/events', id]);
  }

  protected create({ from, to }: TimeRange): void {
    this.form.set({ eventId: null, name: 'Новое мероприятие', startsAt: from, endsAt: to });
  }

  protected createTomorrow(): void {
    this.create(suggestedDates(this.now(), this.now()));
  }
}
