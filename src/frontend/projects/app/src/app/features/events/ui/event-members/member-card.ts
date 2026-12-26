import { Component, computed, input, linkedSignal, output, signal } from '@angular/core';
import { Button, Checkbox } from '@vyat/ui';

import { EventDetails } from '../../domain/event-details';
import { canAssignRoles, canRemove, Member, MemberCommands, roleChoices } from '../../domain/members';
import { EventRole } from '../../domain/roles';

/** The content of the card "Изменить": the roles of a member and removing them from the event. */
@Component({
  selector: 'app-member-card',
  imports: [Button, Checkbox],
  templateUrl: './member-card.html',
  styleUrl: './member-card.scss',
})
export class MemberCard {
  readonly event = input.required<EventDetails>();
  readonly member = input.required<Member>();
  readonly roles = input.required<readonly EventRole[]>();
  readonly commands = input.required<MemberCommands>();

  readonly finished = output<'saved' | 'removed'>();

  protected readonly choices = computed(() =>
    canAssignRoles(this.event()) ? roleChoices(this.roles(), this.event(), this.member()) : [],
  );
  protected readonly removable = computed(() => canRemove(this.event(), this.member()));
  protected readonly busy = signal<'save' | 'remove' | null>(null);

  private readonly current = computed(() => new Set(this.member().roles.map(({ id }) => id)), { equal: sameSet });
  /** Not lost when the list is refreshed with the same roles. */
  protected readonly selected = linkedSignal<ReadonlySet<string>>(() => this.current());
  protected readonly changed = computed(() => !sameSet(this.selected(), this.current()));

  protected toggle(id: string, checked: boolean): void {
    this.selected.update((selected) => {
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
    await this.commands().assignRoles(this.member(), [...this.selected()]);
    this.busy.set(null);
    this.finished.emit('saved');
  }

  protected async remove(): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set('remove');
    const removed = await this.commands().remove(this.member());
    this.busy.set(null);
    if (removed) {
      this.finished.emit('removed');
    }
  }
}

function sameSet(a: ReadonlySet<string>, b: ReadonlySet<string>): boolean {
  return a.size === b.size && [...a].every((item) => b.has(item));
}
