import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ModulesService {
  private restService = inject(RestService);
  apiName = 'default';

  getModules = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/modules/',
      },
      { apiName: this.apiName, ...config },
    );

  getModulesByModuleIdEnabled = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/modules/${moduleId}/enabled`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdDisable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/modules/${moduleId}/disable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdEnable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/modules/${moduleId}/enable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesRegister = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/modules/register',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
