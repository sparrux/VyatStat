import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  untracked,
  viewChildren,
} from '@angular/core';
import { BudContext, Button, Icon, Row, Skeleton } from '@vyat/ui';

import { permissionsText, RoleCommands } from '../../domain/role-values';
import { EventRole, RolePermissions } from '../../domain/roles';
import { RoleForm } from './role-form';

/** The section "Роли и права" of the menu "⋯": the list of roles, and a page for one role or for a new one. */
@Component({
  selector: 'app-event-roles',
  imports: [Button, Icon, RoleForm, Row, Skeleton],
  templateUrl: './event-roles.html',
  styleUrl: './event-roles.scss',
})
export class EventRoles {
  /** Empty while they are loading: every event has the built-in ones. */
  readonly roles = input.required<readonly EventRole[]>();
  /** The rights of the user. */
  readonly access = input.required<RolePermissions>();
  readonly commands = input.required<RoleCommands>();
  readonly turn = input.required<BudContext['turn']>();

  protected readonly permissionsText = permissionsText;

  /** The id of the open role, `new` for the one that is being created. */
  private readonly openedId = signal<string | null>(null);
  /** `undefined` when the list is shown. */
  protected readonly opened = computed<EventRole | null | undefined>(() => {
    const id = this.openedId();
    return id === 'new' ? null : this.roles().find((role) => role.id === id);
  });

  private readonly injector = inject(Injector);
  private readonly buttons = viewChildren<unknown, ElementRef<HTMLElement>>('open', { read: ElementRef });

  constructor() {
    // The open role has been deleted, maybe by someone else
    effect(() => {
      if (this.openedId() !== null && this.opened() === undefined && this.roles().length > 0) {
        untracked(() => {
          this.finish();
        });
      }
    });
  }

  protected show(role: EventRole | null): void {
    const id = role?.id ?? 'new';
    this.turn()({
      heading: role?.name ?? 'Новая роль',
      closed: () => {
        this.showList(id);
      },
    });
    this.openedId.set(id);
  }

  protected finish(): void {
    const id = this.openedId();
    this.turn()(null);
    this.showList(id);
  }

  private showList(from: string | null): void {
    this.openedId.set(null);
    afterNextRender(
      () => {
        // The last button creates a role: the focus goes there also when the role has been deleted
        const buttons = this.buttons().map(({ nativeElement }) => nativeElement);
        (buttons.find(({ dataset }) => dataset['role'] === from) ?? buttons.at(-1))?.focus();
      },
      { injector: this.injector },
    );
  }
}
