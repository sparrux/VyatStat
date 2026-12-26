import { Component, computed, input } from '@angular/core';
import { Badge, BadgeVariant, IconName } from '@vyat/ui';

import { EventStatus, statusNames } from '../domain/event-item';

const badges: Readonly<Record<EventStatus, { variant: BadgeVariant; icon: IconName }>> = {
  draft: { variant: 'dashed', icon: 'edit' },
  published: { variant: 'raised', icon: 'calendar' },
  ongoing: { variant: 'filled', icon: 'play' },
  completed: { variant: 'pressed', icon: 'check' },
  cancelled: { variant: 'pressed', icon: 'close' },
};

@Component({
  selector: 'app-event-status-badge',
  imports: [Badge],
  template: `<vyat-badge [variant]="badge().variant" [icon]="badge().icon" [struck]="status() === 'cancelled'">{{
    name()
  }}</vyat-badge>`,
})
export class EventStatusBadge {
  readonly status = input.required<EventStatus>();

  protected readonly badge = computed(() => badges[this.status()]);
  protected readonly name = computed(() => statusNames[this.status()]);
}
