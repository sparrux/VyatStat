import { Routes } from '@angular/router';

import { namedUserOnly } from './core/auth/session-guards';
import { MainLayout } from './core/layout/main-layout';

export const routes: Routes = [
  {
    path: '',
    component: MainLayout,
    canActivate: [namedUserOnly],
    loadChildren: () => import('./features/events/pages/events.routes').then((file) => file.eventsRoutes),
  },
  {
    path: '',
    loadComponent: () => import('./core/layout/sign-in-layout').then((file) => file.SignInLayout),
    loadChildren: () => import('./features/identity/pages/identity.routes').then((file) => file.identityRoutes),
  },
  {
    path: 'welcome',
    loadChildren: () => import('./features/identity/pages/identity.routes').then((file) => file.welcomeRoutes),
  },
  { path: '**', redirectTo: '' },
];
