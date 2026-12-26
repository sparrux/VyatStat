import { Routes } from '@angular/router';

import { LoginPage } from './login-page';
import { RegisterPage } from './register-page';

export const identityRoutes: Routes = [
  { path: 'login', title: 'Вход — VyatStat', component: LoginPage },
  { path: 'register', title: 'Регистрация — VyatStat', component: RegisterPage },
];
