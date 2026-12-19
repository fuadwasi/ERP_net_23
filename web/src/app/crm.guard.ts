import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { ModulesService } from './proxy/api/modules.service';

export const crmGuard: CanActivateFn = async (route) => {
  const api = inject(ApiService);
  const router = inject(Router);
  const modules = inject(ModulesService);
  if (!api.token() || !api.user()) return router.createUrlTree(['/login']);
  if (!api.tenantId()) return router.createUrlTree(['/dashboard']);
  try {
    const enabled = await firstValueFrom(modules.getModulesByModuleIdEnabled('crm.quotations'));
    if (!enabled?.enabled) return router.createUrlTree(['/dashboard']);
    const workspace: any = await api.getMyWorkspace();
    const permissions: string[] = Array.isArray(workspace?.permissions)
      ? workspace.permissions
      : [];
    if (!permissions.some((p) => p.startsWith('crm.'))) return router.createUrlTree(['/dashboard']);
    const required = route.data?.['crmPermission'] as string | undefined;
    if (required && !permissions.includes(required)) return router.createUrlTree(['/dashboard']);
    return true;
  } catch {
    return router.createUrlTree(['/dashboard']);
  }
};
