import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ErpCompatibilityService {
  private restService = inject(RestService);
  apiName = 'default';

  getApplicationConfiguration = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/abp/application-configuration',
      },
      { apiName: this.apiName, ...config },
    );

  getApplicationLocalization = (cultureName?: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/abp/application-localization',
        params: { cultureName },
      },
      { apiName: this.apiName, ...config },
    );
}
