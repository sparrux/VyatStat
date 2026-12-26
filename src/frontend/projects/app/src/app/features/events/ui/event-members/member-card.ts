import { Component, computed, DestroyRef, inject, input, linkedSignal, output, signal } from '@angular/core';
import { Button, Checkbox } from '@vyat/ui';

import { Failure } from '../../../../shared/failure';
import { EventDetails } from '../../domain/event-details';
import { canAssignRoles, canRemove, Member, MemberCommands, roleChoices } from '../../domain/members';
import { EventRole } from '../../domain/roles';

/** The content of the card "Изменить": the roles of a member and removing them from the event. */
@Component({
  selector: 'app-member-card',
  imports: [Button, Checkbox, Failure],
  templateUrl: './member-card.html',
  styleUrl: './member-card.scss',
})
export class MemberCard {
  readonly event = input.required<EventDetails>();
  readonly member = input.required<Member>();
  readonly roles = input.required<readonly EventRole[]>();
  readonly commands = input.required<Pick<MemberCommands, 'assignRoles' | 'remove'>>();

  readonly saved = output();

  protected readonly choices = computed(() =>
    canAssignRoles(this.event()) ? roleChoices(this.roles(), this.event(), this.member()) : [],
  );
  protected readonly removable = computed(() => canRemove(this.event(), this.member()));
  protected readonly busy = signal<'save' | 'remove' | null>(null);
  protected readonly failure = signal<string | null>(null);

  private readonly destroyRef = inject(DestroyRef);

  private readonly current = computed(() => new Set(this.member().roles.map(({ id }) => id)), { equal: sameSet });
  /** The changes of the user stay when the list is read again. */
  private readonly checked = linkedSignal<ReadonlySet<string>, ReadonlySet<string>>({
    source: this.current,
    computation: (current, previous) =>
      previous && !sameSet(previous.value, previous.source) ? previous.value : current,
  });
  /** Without the roles that have been deleted meanwhile. */
  protected readonly selected = computed<ReadonlySet<string>>(
    () => new Set(this.roles().flatMap(({ id }) => (this.checked().has(id) ? [id] : []))),
  );
  protected readonly changed = computed(() => !sameSet(this.selected(), this.current()));

  protected toggle(id: string, checked: boolean): void {
    this.checked.update((selected) => {
      const next = new Set(selected);
      if (checked) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });
  }

  protected async save(): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set('save');
    this.failure.set(null);
    const { done, failure } = await this.commands().assignRoles(this.member(), [...this.selected()]);
    this.busy.set(null);
    this.failure.set(failure);
    // The card has disappeared if the user has taken the right to change the roles from themselves
    if (done && !this.destroyRef.destroyed) {
      this.saved.emit();
    }
  }

  protected async remove(): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set('remove');
    this.failure.set(null);
    // The card disappears together with the member
    const { failure } = await this.commands().remove(this.member());
    this.busy.set(null);
    this.failure.set(failure);
  }
}

function sameSet(a: ReadonlySet<string>, b: ReadonlySet<string>): boolean {
  return a.size === b.size && [...a].every((item) => b.has(item));
}
