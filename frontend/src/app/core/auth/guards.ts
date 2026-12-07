import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Auth } from './auth';
import { Notifier } from '../http/notifier';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(Auth);
  if (auth.isAuthenticated()) return true;

  const expired = auth.session() !== null;
  if (expired) auth.clear();
  return inject(Router).createUrlTree(['/login'], {
    queryParams: { returnUrl: state.url === '/' ? null : state.url, expired: expired ? '1' : null },
  });
};

export const adminGuard: CanActivateFn = () => {
  if (inject(Auth).isAdmin()) return true;
  inject(Notifier).info('access.denied');
  return inject(Router).createUrlTree(['/']);
};

export const guestGuard: CanActivateFn = () => {
  return inject(Auth).isAuthenticated() ? inject(Router).createUrlTree(['/']) : true;
};
