import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ConfigurationService {
  private restService = inject(RestService);
  apiName = 'default';

  getConfigDefinitions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/config/definitions',
      },
      { apiName: this.apiName, ...config },
    );

  getConfigHistory = (key: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/config/history',
        params: { key },
      },
      { apiName: this.apiName, ...config },
    );

  getConfigResolve = (
    key: string,
    branch?: string,
    module?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/config/resolve',
        params: { key, branch, module },
      },
      { apiName: this.apiName, ...config },
    );

  postConfigDefinitions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/config/definitions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putConfigValues = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/v1/config/values',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
