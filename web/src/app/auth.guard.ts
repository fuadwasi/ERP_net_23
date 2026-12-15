import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { ApiService } from './api.service';

export const authGuard: CanActivateFn = () => {
  const api = inject(ApiService);
  const router = inject(Router);
  if (api.token() && api.user()) return true;
  return router.createUrlTree(['/login']);
};

export const platformGuard: CanActivateFn = () => {
  const api = inject(ApiService);
  const router = inject(Router);
  if (api.user()?.isPlatformAdmin) return true;
  return router.createUrlTree(['/dashboard']);
};
