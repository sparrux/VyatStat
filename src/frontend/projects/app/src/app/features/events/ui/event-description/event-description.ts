import { Component, computed, input } from '@angular/core';

import { splitLinks } from '../../domain/text-links';

/** A plain text: its paragraphs are kept, its links can be opened. */
@Component({
  selector: 'app-event-description',
  templateUrl: './event-description.html',
  styleUrl: './event-description.scss',
})
export class EventDescription {
  readonly text = input.required<string>();

  protected readonly parts = computed(() => splitLinks(this.text()));
}
