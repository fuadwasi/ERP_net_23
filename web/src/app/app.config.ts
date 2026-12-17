import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { TENANT_NOT_FOUND_BY_NAME, provideAbpCore, withOptions } from '@abp/ng.core';
import { provideAbpThemeShared } from '@abp/ng.theme.shared';
import { routes } from './app.routes';
import { ERP_ROUTE_PROVIDER } from './erp-route.provider';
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
    ERP_ROUTE_PROVIDER,
    // ERP resolves tenants from JWT/header context rather than the ABP
    // tenant-not-found modal; avoid constructing the theme modal handler
    // during the async ABP core initializer.
    { provide: TENANT_NOT_FOUND_BY_NAME, useValue: () => undefined },
  ],
};
