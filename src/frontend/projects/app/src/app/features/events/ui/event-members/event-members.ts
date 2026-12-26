import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  viewChild,
} from '@angular/core';
import { Avatar, Button, Icon, Popover, Row, Skeleton } from '@vyat/ui';

import { EndOfList } from '../../../../shared/end-of-list';
import { ActionResult } from '../../domain/action-result';
import { counted } from '../../domain/date-text';
import { EventDetails } from '../../domain/event-details';
import { LoadedList } from '../../domain/loaded-list';
import { canAddMembers, canAssignRoles, canRemove, FoundUser, Member, MemberCommands } from '../../domain/members';
import { EventRole } from '../../domain/roles';
import { AddMember } from './add-member';
import { MemberCard } from './member-card';

/** The members of the event with their roles; those who may, add members, change their roles and remove them here. */
@Component({
  selector: 'app-event-members',
  imports: [AddMember, Avatar, Button, EndOfList, Icon, MemberCard, Popover, Row, Skeleton],
  templateUrl: './event-members.html',
  styleUrl: './event-members.scss',
})
export class EventMembers {
  readonly event = input.required<EventDetails>();
  /** `null` while the first ones are loading. */
  readonly members = input.required<LoadedList<Member> | null>();
  readonly roles = input.required<readonly EventRole[]>();
  /** The users found for the card "Добавить". */
  readonly users = input.required<LoadedList<FoundUser> | null>();
  readonly commands = input.required<MemberCommands>();

  readonly more = output();
  readonly searched = output<string>();
  readonly moreUsers = output();

  protected readonly heading = computed(() => {
    const total = this.members()?.total;
    return total === undefined ? 'Участники' : counted(total, 'участник', 'участника', 'участников');
  });
  protected readonly canAdd = computed(() => canAddMembers(this.event()));

  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  protected readonly canChange = (member: Member) => canAssignRoles(this.event()) || canRemove(this.event(), member);
  protected readonly roleNames = ({ roles }: Member) => roles.map(({ name }) => name).join(', ');

  /** The card of a member may disappear before its action ends, so the focus is kept here. */
  protected readonly cardCommands: Pick<MemberCommands, 'assignRoles' | 'remove'> = {
    assignRoles: (member, roleIds) => this.keepFocus(this.commands().assignRoles(member, roleIds)),
    remove: (member) => this.keepFocus(this.commands().remove(member)),
  };

  private async keepFocus(action: Promise<ActionResult>): Promise<ActionResult> {
    const result = await action;
    if (!this.destroyRef.destroyed) {
      afterNextRender(
        () => {
          // The button of the card has disappeared: with the member or with the own right to change the roles
          if (document.activeElement === document.body) {
            this.title().nativeElement.focus({ preventScroll: true });
          }
        },
        { injector: this.injector },
      );
    }
    return result;
  }
}
