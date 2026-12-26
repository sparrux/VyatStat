import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { IdentityService } from '../../api';
import { isRefusedWith, refusalOf } from '../api-errors';
import { Connection } from '../connection/connection';

export interface User {
  readonly id: string;
  readonly login: string;
  /** A user has no nickname from the registration until the page `/welcome/say-my-name`. */
  readonly nickname: string | null;
}

/**
 * The signed-in user and everything that changes them. The session itself is a cookie that scripts do not see
 * (ADR-021). The methods throw the errors of the API that they do not name in their results.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly identity = inject(IdentityService);
  private readonly connection = inject(Connection);

  private readonly current = signal<User | null>(null);
  private loaded?: Promise<void>;
  /** The CSRF token belongs to the user, so it is of no use after the session has ended by itself. */
  private hasToken = false;

  readonly user = this.current.asReadonly();

  /** Finds out who the user is, once; without the connection it waits. */
  async load(): Promise<User | null> {
    await (this.loaded ??= this.start());
    return this.current();
  }

  async logIn(login: string, password: string): Promise<'done' | 'refused'> {
    await this.load();
    await this.renewToken();
    try {
      await firstValueFrom(this.identity.logInUser({ login, password }));
    } catch (error) {
      if (isRefusedWith(error, 'Identity.Session.InvalidCredentials')) {
        return 'refused';
      }
      throw error;
    }
    await this.readUser();
    return 'done';
  }

  /** The new user is signed in at once. */
  async register(inviteCode: string, login: string, password: string): Promise<'done' | 'login-taken' | 'refused'> {
    await this.load();
    await this.renewToken();
    try {
      await firstValueFrom(this.identity.registerUser({ inviteCode, login, password, email: null }));
    } catch (error) {
      if (isRefusedWith(error, 'Identity.Login.Taken')) {
        return 'login-taken';
      }
      if (isRefusedWith(error, 'Identity.Registration.InviteInvalid')) {
        return 'refused';
      }
      throw error;
    }
    await this.readUser();
    return 'done';
  }

  async saveNickname(nickname: string): Promise<void> {
    await firstValueFrom(this.identity.updateCurrentUser({ nickname }));
    await this.readUser();
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<'done' | 'refused'> {
    try {
      await firstValueFrom(this.identity.changePassword({ currentPassword, newPassword }));
      return 'done';
    } catch (error) {
      if (isRefusedWith(error, 'Identity.Password.CurrentInvalid')) {
        return 'refused';
      }
      throw error;
    }
  }

  async logOut(): Promise<void> {
    try {
      await firstValueFrom(this.identity.logOutUser());
      this.current.set(null);
    } catch (error) {
      // The session has already ended by itself
      if (!isRefusedWith(error, 'Common.Unauthorized')) {
        throw error;
      }
    }
  }

  /** The API has said that there is no session any more. */
  end(): void {
    this.current.set(null);
    this.hasToken = false;
  }

  /** The API has said that the user has no nickname: another one has signed in, in another tab. */
  forgetNickname(): void {
    this.current.update((user) => user && { ...user, nickname: null });
  }

  private async start(): Promise<void> {
    await this.readUser();
    await this.insist(() => this.renewToken());
  }

  private async readUser(): Promise<void> {
    const user = await this.insist(() => this.askUser());
    this.current.set(user);
  }

  private async askUser(): Promise<User | null> {
    try {
      const { id, login, nickname } = await firstValueFrom(this.identity.getCurrentUser());
      return { id, login, nickname };
    } catch (error) {
      if (isRefusedWith(error, 'Common.Unauthorized')) {
        return null;
      }
      throw error;
    }
  }

  private async renewToken(): Promise<void> {
    if (!this.hasToken) {
      await firstValueFrom(this.identity.getAntiforgeryToken());
      this.hasToken = true;
    }
  }

  /** The site cannot go on without the answer, so any failure looks like a lost connection until it comes. */
  private async insist<T>(ask: () => Promise<T>): Promise<T> {
    for (;;) {
      try {
        return await ask();
      } catch (error) {
        // Throws again what is not about a request
        refusalOf(error);
        this.connection.lose();
        await this.connection.restored();
      }
    }
  }
}
