import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ModulesService {
  private restService = inject(RestService);
  apiName = 'default';

  getModules = (page: number = 1, pageSize: number = 20, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/modules/',
        params: { page, pageSize },
      },
      { apiName: this.apiName, ...config },
    );

  getModulesByModuleIdEnabled = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/modules/${moduleId}/enabled`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdDisable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/modules/${moduleId}/disable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdEnable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/modules/${moduleId}/enable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdGlobalEnable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/modules/${moduleId}/global-enable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesByModuleIdGlobalDisable = (moduleId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/modules/${moduleId}/global-disable`,
      },
      { apiName: this.apiName, ...config },
    );

  postModulesRegister = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/modules/register',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
