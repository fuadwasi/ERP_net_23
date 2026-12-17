import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ConfigurationService {
  private restService = inject(RestService);
  apiName = 'default';

  getConfigPlatformValues = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/config/platform-values',
      },
      { apiName: this.apiName, ...config },
    );

  getConfigDefinitions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/config/definitions',
      },
      { apiName: this.apiName, ...config },
    );

  getConfigHistory = (key: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/config/history',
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
        url: '/api/app/config/resolve',
        params: { key, branch, module },
      },
      { apiName: this.apiName, ...config },
    );

  postConfigDefinitions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/config/definitions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putConfigValues = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/app/config/values',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putPlatformUiTheme = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/app/platform/ui/theme',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
