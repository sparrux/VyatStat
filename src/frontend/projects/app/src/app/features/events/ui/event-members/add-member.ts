import { Component, DestroyRef, inject, input, OnInit, output, signal } from '@angular/core';
import { Avatar, Badge, Row, SearchInput, Skeleton, Spinner } from '@vyat/ui';

import { EndOfList } from '../../../../shared/end-of-list';
import { Failure } from '../../../../shared/failure';
import { TYPING_PAUSE } from '../../../../shared/typing-pause';
import { LoadedList } from '../../domain/loaded-list';
import { FoundUser, MemberCommands } from '../../domain/members';

/** The content of the card "Добавить": a click on a user adds them, and the card stays open for the next one. */
@Component({
  selector: 'app-add-member',
  imports: [Avatar, Badge, EndOfList, Failure, Row, SearchInput, Skeleton, Spinner],
  templateUrl: './add-member.html',
  styleUrl: './add-member.scss',
})
export class AddMember implements OnInit {
  /** `null` until the first answer. */
  readonly users = input.required<LoadedList<FoundUser> | null>();
  readonly add = input.required<MemberCommands['add']>();

  /** Also when the card opens, with an empty text: then everyone is shown. */
  readonly searched = output<string>();
  readonly more = output();

  /** The users who are being added. */
  protected readonly adding = signal<ReadonlySet<string>>(new Set());
  protected readonly failure = signal<string | null>(null);

  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.timer);
    });
  }

  ngOnInit(): void {
    this.searched.emit('');
  }

  protected type(text: string): void {
    clearTimeout(this.timer);
    this.timer = setTimeout(() => {
      this.searched.emit(text);
    }, TYPING_PAUSE);
  }

  protected async choose(user: FoundUser): Promise<void> {
    if (user.participates || this.adding().has(user.id)) {
      return;
    }
    this.adding.update((ids) => new Set(ids).add(user.id));
    this.failure.set(null);
    const { failure } = await this.add()(user);
    // Another user may have been added meanwhile
    this.failure.update((shown) => failure ?? shown);
    this.adding.update((ids) => new Set([...ids].filter((id) => id !== user.id)));
  }
}
