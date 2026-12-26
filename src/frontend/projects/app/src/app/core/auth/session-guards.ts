import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { Session } from './session';

/** The pages of the site: a guest signs in first, a user without a nickname gives it first. Both then come back. */
export const namedUserOnly: CanActivateFn = (_, { url }) => {
  const user = inject(Session).user();
  if (user?.nickname) {
    return true;
  }
  const page = user ? '/welcome/say-my-name' : '/login';
  return inject(Router).createUrlTree([page], { queryParams: url === '/' ? {} : { returnUrl: url } });
};

/** The page that asks for the nickname has nothing to do for anybody else. */
export const unnamedUserOnly: CanActivateFn = () => {
  const user = inject(Session).user();
  return user && !user.nickname ? true : inject(Router).createUrlTree([user ? '/' : '/login']);
};
