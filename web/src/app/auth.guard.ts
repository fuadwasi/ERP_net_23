import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { ApiService } from './api.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const api = inject(ApiService);
  const router = inject(Router);
  if (!api.token() || !api.user()) return router.createUrlTree(['/login']);
  const url = state?.url ?? '';
  if (api.user()?.isPlatformAdmin && !api.tenantId() && !url.startsWith('/platform')) {
    return router.createUrlTree(['/platform']);
  }
  return true;
};

export const platformGuard: CanActivateFn = () => {
  const api = inject(ApiService);
  const router = inject(Router);
  if (api.user()?.isPlatformAdmin) return true;
  return router.createUrlTree(['/dashboard']);
};
