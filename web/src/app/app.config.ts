import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { HTTP_INTERCEPTORS } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import {
  NAVIGATE_TO_MANAGE_PROFILE,
  TENANT_NOT_FOUND_BY_NAME,
  provideAbpCore,
  withOptions,
} from '@abp/ng.core';
import { HTTP_ERROR_HANDLER, provideAbpThemeShared } from '@abp/ng.theme.shared';
import { provideThemeBasicConfig } from '@abp/ng.theme.basic';
import { EMPTY } from 'rxjs';
import { routes } from './app.routes';
import { ERP_ROUTE_PROVIDER } from './erp-route.provider';
import { ERP_NAV_ITEMS_PROVIDER } from './erp-header-controls.component';
import { ErpAuthInterceptor } from './erp-auth.interceptor';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideAbpCore(
      withOptions({
        environment,
        // The ERP UI keeps its existing date/number formatting services and
        // JWT/MFA session flow; ABP Angular core still loads application
        // configuration and localization from the ABP compatibility endpoints.
        registerLocaleFn: () => Promise.resolve({ default: null }),
        skipInitAuthService: true,
      }),
    ),
    provideAbpThemeShared(),
    // ERP screens display errors inline and map them through ApiError; suppress
    // ABP's global error screen/confirmation overlay so validation errors never
    // block the user from correcting and resubmitting a form.
    { provide: HTTP_ERROR_HANDLER, useValue: () => EMPTY },
    provideThemeBasicConfig(),
    ERP_ROUTE_PROVIDER,
    ERP_NAV_ITEMS_PROVIDER,
    { provide: HTTP_INTERCEPTORS, useClass: ErpAuthInterceptor, multi: true },
    // ERP resolves tenants from JWT/header context rather than the ABP
    // tenant-not-found modal; avoid constructing the theme modal handler
    // during the async ABP core initializer.
    { provide: TENANT_NOT_FOUND_BY_NAME, useValue: () => undefined },
    { provide: NAVIGATE_TO_MANAGE_PROFILE, useValue: () => undefined },
  ],
};
