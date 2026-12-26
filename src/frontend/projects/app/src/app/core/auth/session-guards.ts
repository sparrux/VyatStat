import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { returnTo } from './return-url';
import { Session } from './session';

/** The pages of the site: a guest signs in first, a user without a nickname gives it first. Both then come back. */
export const namedUserOnly: CanActivateFn = async (_, { url }) => {
  const router = inject(Router);
  const user = await inject(Session).load();
  if (user?.nickname) {
    return true;
  }
  return router.createUrlTree([user ? '/welcome/say-my-name' : '/login'], returnTo(url));
};

/** The page that asks for the nickname has nothing to do for anybody else. */
export const unnamedUserOnly: CanActivateFn = async () => {
  const router = inject(Router);
  const user = await inject(Session).load();
  return user && !user.nickname ? true : router.createUrlTree([user ? '/' : '/login']);
};
