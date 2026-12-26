import { Injectable, signal } from '@angular/core';

export interface User {
  readonly login: string;
  /** A user has no nickname from the registration until the page `/welcome/say-my-name`. */
  readonly nickname: string | null;
}

const answer = () => new Promise<void>((resolve) => setTimeout(resolve, 300));

/**
 * The signed-in user and everything that changes them. Sample data until the pages are connected to the API (#68): a
 * reload returns the sample user. Values that show the errors:
 * - the password `Wrong-1` is wrong, both on the sign-in and as the current one;
 * - the login `newcomer` signs in without a nickname;
 * - the login `sever.k` is taken on the registration;
 * - the invitation code `wrong` does not work.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly current = signal<User | null>({ login: 'sever.k', nickname: 'Север' });

  readonly user = this.current.asReadonly();

  async logIn(login: string, password: string): Promise<'done' | 'refused'> {
    await answer();
    if (password === 'Wrong-1') {
      return 'refused';
    }
    this.current.set({ login, nickname: login === 'newcomer' ? null : 'Север' });
    return 'done';
  }

  /** The new user is signed in at once. */
  async register(inviteCode: string, login: string, password: string): Promise<'done' | 'login-taken' | 'refused'> {
    await answer();
    if (inviteCode === 'wrong' || !password) {
      return 'refused';
    }
    if (login.toLowerCase() === 'sever.k') {
      return 'login-taken';
    }
    this.current.set({ login, nickname: null });
    return 'done';
  }

  async saveNickname(nickname: string): Promise<void> {
    await answer();
    this.current.update((user) => user && { ...user, nickname });
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<'done' | 'refused'> {
    await answer();
    return currentPassword === 'Wrong-1' || !newPassword ? 'refused' : 'done';
  }

  logOut(): void {
    this.current.set(null);
  }
}
