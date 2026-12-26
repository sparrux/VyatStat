import { Injectable, signal } from '@angular/core';

import { EventDetails, RejectionReason } from '../domain/event-details';
import { joinPermissions } from '../domain/roles';
import { createSampleEvents, USER } from './sample-events';
import { createMember, createSamplePeople, EventPeople, participantRoles } from './sample-people';

/**
 * Stands for the server until the pages are connected to the API (#68): what is done with an event changes its people
 * and the other way round. A reload returns the first state.
 */
@Injectable({ providedIn: 'root' })
export class SampleState {
  readonly events = signal(createSampleEvents(Date.now()));

  /** The people of an event appear here when they are needed for the first time. */
  readonly people = signal<ReadonlyMap<string, EventPeople>>(new Map());

  answer(): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, 300));
  }

  changeEvent(id: string, changes: Partial<EventDetails>): void {
    this.events.update((events) =>
      events.map((event) => (event.id === id ? { ...event, ...changes } : event)).filter(isVisible),
    );
  }

  /** Creates the people of the event if they are not known yet. */
  changePeople(id: string, change: (people: EventPeople) => Partial<EventPeople> = () => ({})): void {
    const event = this.events().find((item) => item.id === id);
    const people = this.people().get(id) ?? (event && createSamplePeople(event, Date.now()));
    if (people) {
      this.people.update((all) => new Map(all).set(id, { ...people, ...change(people) }));
    }
  }

  /** The rights of the user follow their roles. */
  updateAccess(id: string): void {
    const people = this.people().get(id);
    const own = people?.members.find(({ isSelf }) => isSelf);
    if (people && own) {
      const roles = people.roles.filter((role) => own.roles.some((item) => item.id === role.id));
      this.changeEvent(id, {
        access: {
          ...joinPermissions(roles.map(({ permissions }) => permissions)),
          isCreator: roles.some(({ kind }) => kind === 'creator'),
        },
      });
    }
  }

  /** Makes a user a participant; a pending application of theirs is approved. */
  admit(id: string, nickname: string): void {
    this.changePeople(id, ({ roles, members, pending, history }) => {
      if (members.some((member) => member.nickname === nickname)) {
        return {};
      }
      const application = pending.find((item) => item.nickname === nickname);
      const now = Date.now();
      return {
        members: [...members, createMember(nickname, now, participantRoles(roles))],
        pending: pending.filter((item) => item !== application),
        history: application
          ? [{ ...application, resolvedAt: now, outcome: { status: 'approved' } }, ...history]
          : history,
      };
    });
  }

  admitSelf(id: string): void {
    this.admit(id, USER);
    this.updateAccess(id);
  }

  removeSelf(id: string): void {
    this.changePeople(id, ({ members }) => ({ members: members.filter(({ isSelf }) => !isSelf) }));
  }

  /** Rejects one application or, without its id, all that wait for a decision. */
  reject(id: string, reason: RejectionReason, registrationId?: string): void {
    this.changePeople(id, ({ pending, history }) => {
      const rejected = pending.filter((item) => registrationId === undefined || item.id === registrationId);
      const resolvedAt = Date.now();
      return {
        pending: pending.filter((item) => !rejected.includes(item)),
        history: [
          ...rejected.map((item) => ({ ...item, resolvedAt, outcome: { status: 'rejected', reason } as const })),
          ...history,
        ],
      };
    });
  }
}

/** A draft and a private event are only for their members and, a private one, for those who wait for a decision. */
const isVisible = ({ participates, status, isPrivate, ownRegistration }: EventDetails) =>
  participates || (status !== 'draft' && (!isPrivate || ownRegistration?.status === 'pending'));
