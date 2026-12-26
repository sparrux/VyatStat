import { NavigationExtras } from '@angular/router';

/** For a page that the user has to pass first: it opens the wanted page after itself. */
export const returnTo = (url: string): NavigationExtras => ({ queryParams: url === '/' ? {} : { returnUrl: url } });
