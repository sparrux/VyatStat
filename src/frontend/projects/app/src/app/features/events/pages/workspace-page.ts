import { NgTemplateOutlet } from '@angular/common';
import { afterNextRender, Component, computed, ElementRef, input, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Card, EmptyState, SearchInput, Tab, Tabs } from '@vyat/ui';

import { injectWideScreen } from '../../../shared/wide-screen';
import { sampleEvents } from '../data-access/sample-events';

/** The main page: search, the timeline and the selected event. Its blocks are placeholders until their own tasks. */
@Component({
  selector: 'app-workspace-page',
  imports: [Button, Card, EmptyState, NgTemplateOutlet, RouterLink, SearchInput, Tab, Tabs],
  templateUrl: './workspace-page.html',
  styleUrl: './workspace-page.scss',
})
export class WorkspacePage {
  /** From the address `/events/<id>`. */
  readonly eventId = input<string>();

  protected readonly wide = injectWideScreen();
  protected readonly events = sampleEvents;
  protected readonly event = computed(() => this.events.find(({ id }) => id === this.eventId()));

  private readonly information = viewChild<unknown, ElementRef<HTMLElement>>('information', { read: ElementRef });

  constructor() {
    // Only for a page opened by the link of an event: a later selection does not move the page
    afterNextRender(() => {
      if (!this.wide()) {
        this.information()?.nativeElement.scrollIntoView();
      }
    });
  }
}
