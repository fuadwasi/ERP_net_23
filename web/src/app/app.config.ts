import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideAbpCore, withOptions } from '@abp/ng.core';
import { routes } from './app.routes';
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
  ],
};
