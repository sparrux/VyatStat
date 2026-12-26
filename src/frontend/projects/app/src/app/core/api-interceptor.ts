import { Dialog } from '@angular/cdk/dialog';
import { HttpEventType, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';

import { refusalOf } from './api-errors';
import { returnTo } from './auth/return-url';
import { Session } from './auth/session';
import { Connection } from './connection/connection';

/** What every answer of the API may tell besides its data: there is no connection, no session, no nickname. */
export const apiInterceptor: HttpInterceptorFn = (request, next) => {
  const connection = inject(Connection);
  const session = inject(Session);
  const router = inject(Router);
  const dialog = inject(Dialog);

  const leaveFor = (page: string) => {
    // A question about the page that is being left
    dialog.closeAll();
    // The sign-out opens the sign-in page before its request
    if (!router.url.startsWith(page)) {
      void router.navigate([page], returnTo(router.url));
    }
  };

  return next(request).pipe(
    tap({
      next: ({ type }) => {
        if (type === HttpEventType.Response) {
          connection.restore();
        }
      },
      error: (error: unknown) => {
        const refusal = refusalOf(error);
        if (!refusal) {
          connection.lose();
          return;
        }
        connection.restore();
        // Without a user it is the first request of a guest: the guards of the pages do the rest
        if (!session.user()) {
          return;
        }
        if (refusal.code === 'Common.Unauthorized') {
          session.end();
          leaveFor('/login');
        } else if (refusal.code === 'Identity.Nickname.NotGiven') {
          session.forgetNickname();
          leaveFor('/welcome/say-my-name');
        }
      },
    }),
  );
};
