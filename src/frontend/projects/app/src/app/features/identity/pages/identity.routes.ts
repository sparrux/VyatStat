import { Routes } from '@angular/router';

import { unnamedUserOnly } from '../../../core/auth/session-guards';
import { LoginPage } from './login-page';
import { RegisterPage } from './register-page';

export const identityRoutes: Routes = [
  { path: 'login', title: 'Вход — VyatStat', component: LoginPage },
  { path: 'register', title: 'Регистрация — VyatStat', component: RegisterPage },
];

/** The page after the registration, without the layout of the sign-in. */
export const welcomeRoutes: Routes = [
  {
    path: 'say-my-name',
    title: 'Как вас зовут? — VyatStat',
    canActivate: [unnamedUserOnly],
    loadComponent: () => import('./say-my-name-page').then((file) => file.SayMyNamePage),
  },
];
