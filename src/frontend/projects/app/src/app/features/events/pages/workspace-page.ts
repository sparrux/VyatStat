import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Button, Card, EmptyState, Question, Questions, Skeleton, Tab, Tabs } from '@vyat/ui';

import { refusalOf } from '../../../core/api-errors';
import { Session } from '../../../core/auth/session';
import { injectNow } from '../../../shared/now';
import { injectUpdates } from '../../../shared/updates';
import { injectWideScreen } from '../../../shared/wide-screen';
import { EventCalendar } from '../data-access/event-calendar';
import { EventFinder } from '../data-access/event-finder';
import { EventMembers as EventPeople } from '../data-access/event-members';
import { actionRefusalText } from '../data-access/event-refusals';
import { Events } from '../data-access/events';
import { ActionResult } from '../domain/action-result';
import { EventAction } from '../domain/event-actions';
import { EventDetails } from '../domain/event-details';
import { EventItem } from '../domain/event-item';
import { EventValues, SaveResult } from '../domain/event-values';
import { MemberCommands } from '../domain/members';
import { Decision, PendingRegistration } from '../domain/registrations';
import { RoleCommands } from '../domain/role-values';
import { TimeRange } from '../domain/time';
import { FormEvent, suggestedDates } from '../domain/timeline/event-dates';
import { EventDescription } from '../ui/event-description/event-description';
import { EventForm } from '../ui/event-form/event-form';
import { EventInformation } from '../ui/event-information/event-information';
import { EventMembers } from '../ui/event-members/event-members';
import { EventRegistrations } from '../ui/event-registrations/event-registrations';
import { EventRoles } from '../ui/event-roles/event-roles';
import { EventSearch } from '../ui/event-search/event-search';
import { Timeline } from '../ui/timeline/timeline';
import { EventEditor } from './event-editor';
import { confirmations, removeMember, removeRole, unsavedChanges } from './event-questions';

/** The main page: the search, the timeline and the selected event. */
@Component({
  selector: 'app-workspace-page',
  imports: [
    ...[Button, Card, EmptyState, Skeleton, Tab, Tabs],
    ...[EventDescription, EventForm, EventInformation, EventMembers, EventRegistrations, EventRoles],
    ...[EventSearch, NgTemplateOutlet, RouterLink, Timeline],
  ],
  // Another user may sign in after this one, so the loaded events live as long as the page
  providers: [Events, EventCalendar, EventFinder, EventPeople],
  templateUrl: './workspace-page.html',
  styleUrl: './workspace-page.scss',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class WorkspacePage {
  /** From the address `/events/<id>`. */
  readonly eventId = input<string>();

  private readonly router = inject(Router);
  private readonly questions = inject(Questions);
  private readonly injector = inject(Injector);
  private readonly session = inject(Session);
  private readonly events = inject(Events);
  protected readonly calendar = inject(EventCalendar);
  protected readonly finder = inject(EventFinder);
  protected readonly people = inject(EventPeople);

  protected readonly now = injectNow();
  protected readonly wide = injectWideScreen();

  /**
   * What the page without an event in its address opens: `undefined` until it is known, `null` when there is none. Then
   * the event goes to the address, so a copied link leads everybody to what is on the screen.
   */
  private readonly nearestId = signal<string | null | undefined>(undefined);
  private readonly currentId = computed(() => this.eventId() ?? this.nearestId());
  /** `undefined` while it is loading, `null` when there is nothing to show. */
  protected readonly event = computed(() => (this.currentId() === null ? null : this.events.selected()));

  protected readonly editor = new EventEditor();

  // About the selected event only: another one starts without them
  protected readonly busy = linkedSignal<string | null | undefined, EventAction | null>({
    source: this.currentId,
    computation: () => null,
  });
  protected readonly failure = linkedSignal<string | null | undefined, string | null>({
    source: this.currentId,
    computation: () => null,
  });

  private readonly article = viewChild<unknown, ElementRef<HTMLElement>>('article', { read: ElementRef });
  private readonly information = viewChild(EventInformation);
  private readonly form = viewChild(EventForm);
  private readonly timeline = viewChild.required(Timeline);

  constructor() {
    effect(() => {
      void this.events.open(this.currentId() ?? null);
    });
    effect(() => {
      const event = this.event() ?? null;
      untracked(() => void this.people.show(event));
    });
    effect(() => {
      if (this.currentId() === undefined) {
        void this.findNearest();
      }
    });
    effect(() => {
      const id = this.nearestId();
      if (this.eventId() !== undefined) {
        // The next visit without an address chooses again
        this.nearestId.set(undefined);
      } else if (id && !this.editor.isOpen() && !this.router.currentNavigation()) {
        // An open form and a page that the user is going to are not interrupted
        untracked(() => void this.router.navigate(['/events', id], { replaceUrl: true }));
      }
    });
    injectUpdates(() => this.update());
    // Only for a page opened by the link of an event: a later selection does not move the page
    afterNextRender(() => {
      if (this.eventId() !== undefined && !this.wide()) {
        this.article()?.nativeElement.scrollIntoView();
      }
    });
  }

  /** Closes the form; asks about its changes first. `false` when the user stays in it. */
  async leaveForm(): Promise<boolean> {
    if (this.editor.changed()) {
      const answer = await this.questions.ask(unsavedChanges);
      if (!answer || (answer === 'save' && !(await this.form()?.submit()))) {
        return false;
      }
    }
    this.editor.close();
    return true;
  }

  /** The form keeps its values by itself, the lists keep their length and the scroll. */
  private async update(): Promise<void> {
    await this.session.refresh();
    if (!this.session.user()) {
      // The page is being left
      return;
    }
    await Promise.all([
      this.calendar.refresh(),
      this.finder.refresh(),
      this.currentId() === null ? this.findNearest() : this.updateEvent(),
    ]);
  }

  private async updateEvent(): Promise<void> {
    await this.events.update(() => this.editor.eventId() !== null);
    await this.people.show(this.event() ?? null);
  }

  private async findNearest(): Promise<void> {
    try {
      this.nearestId.set((await this.calendar.findNearest(Date.now()))?.id ?? null);
    } catch (error) {
      // The session has ended and the page is being left; throws again what is not about a request
      refusalOf(error);
    }
  }

  // The timeline

  protected showRange(range: TimeRange): void {
    void this.calendar.show(range);
    void this.finder.show(range);
  }

  protected async select({ id }: EventItem): Promise<void> {
    if (id !== this.eventId()) {
      // The guard of the route asks about the form
      await this.router.navigate(['/events', id]);
    } else if (await this.leaveForm()) {
      this.focusInformation();
    }
  }

  /** The timeline moves to an event from the list even when this event is already open. */
  protected async openFound(event: EventItem): Promise<void> {
    await this.select(event);
    await this.events.open(this.currentId() ?? null);
    if (event.id === this.currentId() && !this.editor.isOpen()) {
      this.timeline().reveal(event);
      this.afterRender(() => this.information()?.focus({ preventScroll: true }));
    }
  }

  protected async create(range: TimeRange): Promise<void> {
    if (this.editor.isNew() || (await this.leaveForm())) {
      this.editor.create(range);
      this.focusForm();
    }
  }

  protected createTomorrow(): Promise<void> {
    return this.create(suggestedDates(this.now(), this.now()));
  }

  protected moveBar(bar: FormEvent | null): void {
    if (bar) {
      this.editor.setDates({ from: bar.startsAt, to: bar.endsAt });
    }
  }

  // The form

  protected async closeForm(): Promise<void> {
    if (await this.leaveForm()) {
      this.focusInformation();
    }
  }

  protected readonly save = (values: EventValues): Promise<SaveResult> => {
    const id = this.editor.eventId();
    return id === null ? this.events.create(values) : this.events.save(id, values);
  };

  protected async showSaved(id: string): Promise<void> {
    const isNew = this.editor.isNew();
    this.editor.close();
    if (isNew) {
      await this.router.navigate(['/events', id]);
      await this.events.open(id);
    }
    this.focusInformation();
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.editor.changed()) {
      event.preventDefault();
    }
  }

  // The actions of the event

  protected async act(action: EventAction, event: EventDetails): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.failure.set(null);
    if (action === 'edit') {
      this.editor.edit(event);
      this.focusForm();
      return;
    }
    if (action === 'publish' && event.startsAt <= Date.now()) {
      this.failure.set('Опубликовать нельзя: дата начала уже прошла. Измените её в форме');
      return;
    }
    const confirmation = confirmations[action];
    if (confirmation && !(await this.questions.ask(confirmation))) {
      return;
    }

    this.busy.set(action);
    let failure: string | null = null;
    let done = true;
    try {
      await this.run(action, event);
    } catch (error) {
      failure = actionRefusalText(error);
      done = false;
    }
    if (this.currentId() !== event.id) {
      return;
    }
    this.busy.set(null);
    this.failure.set(failure);
    if (!this.event() && done) {
      // Deleted, or a private one that the user has left. After a refusal the page tells that it is not available
      await this.router.navigateByUrl('/', { replaceUrl: true });
    }
    this.afterRender(() => {
      // The button of the action may have disappeared together with the focus
      if (document.activeElement === document.body) {
        this.information()?.focus({ preventScroll: true });
      }
    });
  }

  private run(action: Exclude<EventAction, 'edit'>, { id, ownRegistration }: EventDetails): Promise<void> {
    switch (action) {
      case 'publish':
        return this.events.publish(id);
      case 'open-registration':
        return this.events.openRegistration(id);
      case 'close-registration':
        return this.events.closeRegistration(id);
      case 'apply':
        return this.events.apply(id);
      case 'withdraw':
        return ownRegistration ? this.events.withdraw(id, ownRegistration.id) : Promise.resolve();
      case 'leave':
        return this.events.leave(id);
      case 'cancel':
        return this.events.cancel(id);
      case 'delete':
        return this.events.delete(id);
    }
  }

  // The members, the applications and the roles

  protected readonly memberCommands: MemberCommands = {
    add: ({ id }) => this.change((eventId) => this.people.add(eventId, id)),
    assignRoles: ({ id }, roleIds) => this.change((eventId) => this.people.assignRoles(eventId, id, roleIds)),
    remove: ({ id, nickname }) => this.change((eventId) => this.people.remove(eventId, id), removeMember(nickname)),
  };

  protected readonly decide = ({ id }: PendingRegistration, decision: Decision): Promise<ActionResult> =>
    this.change((eventId) => this.people.decide(eventId, id, decision));

  protected readonly roleCommands: RoleCommands = {
    save: (role, values) => this.change((eventId) => this.people.saveRole(eventId, role, values)),
    remove: ({ id, name }) => this.change((eventId) => this.people.removeRole(eventId, id), removeRole(name)),
  };

  private async change(
    action: (eventId: string) => Promise<void>,
    confirmation?: Question<true>,
  ): Promise<ActionResult> {
    const eventId = this.currentId();
    if (!eventId || (confirmation && !(await this.questions.ask(confirmation)))) {
      return { done: false, failure: null };
    }
    let result: ActionResult = { done: true, failure: null };
    try {
      await action(eventId);
    } catch (error) {
      result = { done: false, failure: actionRefusalText(error) };
    }
    return result;
  }

  private focusForm(): void {
    this.afterRender(() => this.form()?.focus(this.wide() ? 'name' : 'heading'));
  }

  private focusInformation(): void {
    this.afterRender(() => this.information()?.focus());
  }

  private afterRender(action: () => void): void {
    afterNextRender(action, { injector: this.injector });
  }
}
