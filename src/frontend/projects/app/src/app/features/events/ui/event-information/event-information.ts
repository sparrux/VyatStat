import { Component, computed, ElementRef, input, output, TemplateRef, viewChild } from '@angular/core';
import { Badge, BadgeVariant, Bud, BudContext, BudItem, Button, describeTimeZone, IconName, Spinner } from '@vyat/ui';

import { dateTimeRange, durationText, timeLeft } from '../../domain/date-text';
import { EventAction, menuItems, MenuItem, nextStep, rejectionText } from '../../domain/event-actions';
import { EventDetails } from '../../domain/event-details';
import { EventStatus, statusNames } from '../../domain/event-item';
import { browserTimeZone, toLocalTime } from '../../domain/zoned-time';

const badges: Readonly<Record<EventStatus, { variant: BadgeVariant; icon: IconName }>> = {
  draft: { variant: 'dashed', icon: 'edit' },
  published: { variant: 'raised', icon: 'calendar' },
  ongoing: { variant: 'filled', icon: 'play' },
  completed: { variant: 'pressed', icon: 'check' },
  cancelled: { variant: 'pressed', icon: 'close' },
};

const actions: Readonly<Record<MenuItem, { label: string; icon: IconName }>> = {
  publish: { label: 'Опубликовать', icon: 'public' },
  'open-registration': { label: 'Открыть регистрацию', icon: 'requests' },
  'close-registration': { label: 'Закрыть регистрацию', icon: 'lock' },
  apply: { label: 'Участвовать', icon: 'check' },
  withdraw: { label: 'Отозвать', icon: 'close' },
  edit: { label: 'Редактировать', icon: 'edit' },
  requests: { label: 'Заявки', icon: 'requests' },
  roles: { label: 'Роли и права', icon: 'roles' },
  leave: { label: 'Покинуть', icon: 'exit' },
  cancel: { label: 'Отменить мероприятие', icon: 'close' },
  delete: { label: 'Удалить', icon: 'trash' },
};

/** The state, the name and the dates of the event, the next step of the user and the menu "⋯". The rest goes inside. */
@Component({
  selector: 'app-event-information',
  imports: [Badge, Bud, BudItem, Button, Spinner],
  templateUrl: './event-information.html',
  styleUrl: './event-information.scss',
})
export class EventInformation {
  readonly event = input.required<EventDetails>();
  readonly now = input.required<number>();
  /** The action that is being done. */
  readonly busy = input<EventAction | null>(null);
  /** Why the last action has not been done. */
  readonly failure = input<string | null>(null);
  /** The section "Заявки" of the menu. */
  readonly requests = input<TemplateRef<BudContext>>();
  /** The section "Роли и права" of the menu. */
  readonly roles = input<TemplateRef<BudContext>>();
  /** How many applications wait for a decision: the number is on the menu too. */
  readonly waiting = input(0);

  readonly chosen = output<EventAction>();

  protected readonly actions = actions;
  protected readonly badge = computed(() => badges[this.event().status]);
  protected readonly statusName = computed(() => statusNames[this.event().status]);
  protected readonly step = computed(() => nextStep(this.event()));
  protected readonly menu = computed(() => menuItems(this.event()));
  protected readonly rejection = computed(() => rejectionText(this.event()));
  /** An action of the menu is going on: the main button shows only its own. */
  protected readonly menuIsBusy = computed(() => this.menu().some((item) => item === this.busy()));

  private readonly range = computed(() => ({ from: this.event().startsAt, to: this.event().endsAt }));
  protected readonly dates = computed(() => dateTimeRange(this.range(), this.now()));
  /** The dates at the place of the event, only when its clocks do not show the same as the clocks of the user. */
  protected readonly placeDates = computed(() => {
    const { startsAt, endsAt, timeZone } = this.event();
    const own = browserTimeZone();
    if ([startsAt, endsAt].every((time) => toLocalTime(time, timeZone) === toLocalTime(time, own))) {
      return null;
    }
    const { name, offset } = describeTimeZone(timeZone, new Date(startsAt));
    return `${dateTimeRange(this.range(), this.now(), timeZone)} (${name}, ${offset})`;
  });

  protected readonly facts = computed(() => {
    const { status, startsAt, endsAt, timeZone, creator, registrationIsOpen } = this.event();
    const now = this.now();
    return [
      (status === 'draft' || status === 'published') && startsAt > now && `Начнётся ${timeLeft(startsAt, now)}`,
      status === 'ongoing' && `Закончится ${timeLeft(endsAt, now)}`,
      `Длительность: ${durationText(this.range(), timeZone)}`,
      `Создатель: ${creator}`,
      // A guest sees the closed registration in the place of the button
      status === 'published' &&
        this.step()?.kind !== 'registration-closed' &&
        `Регистрация ${registrationIsOpen ? 'открыта' : 'закрыта'}`,
    ].filter((fact) => fact !== false);
  });

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  protected sectionOf(item: MenuItem): TemplateRef<BudContext> | undefined {
    return item === 'requests' ? this.requests() : item === 'roles' ? this.roles() : undefined;
  }

  protected choose(item: MenuItem): void {
    // A section only opens in the menu, it is not an action
    if (item !== 'requests' && item !== 'roles') {
      this.chosen.emit(item);
    }
  }

  focus(options?: FocusOptions): void {
    this.heading().nativeElement.focus(options);
  }
}
