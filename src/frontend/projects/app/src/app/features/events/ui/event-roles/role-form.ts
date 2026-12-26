import { Component, computed, DestroyRef, inject, input, linkedSignal, output, signal } from '@angular/core';
import { disabled, form, FormField, FormRoot, validate } from '@angular/forms/signals';
import { Button, Checkbox, Field, TextInput } from '@vyat/ui';

import { Failure } from '../../../../shared/failure';
import { focusFirstError, shownError } from '../../../../shared/form-errors';
import { ActionResult } from '../../domain/action-result';
import {
  canRemoveRole,
  canRename,
  canSwitch,
  permissionGroups,
  RoleCommands,
  RoleValues,
  roleNameError,
  roleNote,
  sameRoleValues,
  valuesOfRole,
} from '../../domain/role-values';
import { EventRole, RolePermissions } from '../../domain/roles';

/** The name and the rights of one role. What is not saved is lost when the form closes. */
@Component({
  selector: 'app-role-form',
  imports: [Button, Checkbox, Failure, Field, FormField, FormRoot, TextInput],
  templateUrl: './role-form.html',
  styleUrl: './role-form.scss',
})
export class RoleForm {
  /** `null` for a new one. */
  readonly role = input.required<EventRole | null>();
  /** All roles of the event: their names cannot be repeated. */
  readonly roles = input.required<readonly EventRole[]>();
  /** The rights of the user. */
  readonly access = input.required<RolePermissions>();
  readonly commands = input.required<RoleCommands>();

  /** The role has been saved or deleted. */
  readonly finished = output();

  protected readonly groups = permissionGroups;
  protected readonly renamable = computed(() => canRename(this.role()));
  protected readonly removable = computed(() => {
    const role = this.role();
    return role && canRemoveRole(role, this.access()) ? role : null;
  });
  protected readonly note = computed(() => roleNote(this.role(), this.access()));

  private readonly saved = computed(() => valuesOfRole(this.role()), { equal: sameRoleValues });
  /** The changes of the user stay when the role is read again. */
  private readonly values = linkedSignal<RoleValues, RoleValues>({
    source: this.saved,
    computation: (saved, previous) =>
      previous && !sameRoleValues(previous.value, previous.source) ? previous.value : saved,
  });
  protected readonly changed = computed(() => !sameRoleValues(this.values(), this.saved()));

  protected readonly form = form(
    this.values,
    (path) => {
      for (const { key } of permissionGroups.flatMap(({ permissions }) => permissions)) {
        disabled(path.permissions[key], { when: () => !canSwitch(this.role(), key, this.access()) });
      }
      validate(path.name, ({ value }) => {
        const message = this.renamable() ? roleNameError(value(), this.role(), this.roles()) : undefined;
        return message ? { kind: 'role-rule', message } : undefined;
      });
    },
    { submission: { action: () => this.save(), onInvalid: focusFirstError } },
  );
  protected readonly shownError = shownError;
  protected readonly removing = signal(false);
  protected readonly failure = signal<string | null>(null);

  private readonly destroyRef = inject(DestroyRef);

  protected async remove(role: EventRole): Promise<void> {
    if (this.removing() || this.form().submitting()) {
      return;
    }
    this.removing.set(true);
    this.failure.set(null);
    this.finish(await this.commands().remove(role));
    this.removing.set(false);
  }

  private async save(): Promise<undefined> {
    // Enter in the field sends the form also without the button
    if (this.removing() || (this.role() && !this.changed())) {
      return;
    }
    const { name, permissions } = this.values();
    this.failure.set(null);
    this.finish(await this.commands().save(this.role(), { name: name.trim(), permissions }));
  }

  private finish({ done, failure }: ActionResult): void {
    this.failure.set(failure);
    // The form has already disappeared together with a deleted role or with the right to manage the roles
    if (done && !this.destroyRef.destroyed) {
      this.finished.emit();
    }
  }
}
