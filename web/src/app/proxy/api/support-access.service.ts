import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class SupportAccessService {
  private restService = inject(RestService);
  apiName = 'default';

  getSupportAccessGrants = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/support-access/grants',
      },
      { apiName: this.apiName, ...config },
    );

  postPlatformSupportAccessGrants = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/platform/support-access/grants',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postPlatformSupportAccessGrantsByIdAssume = (
    id: string,
    tenantId: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/platform/support-access/grants/${id}/assume`,
        params: { tenantId },
      },
      { apiName: this.apiName, ...config },
    );

  postSupportAccessGrantsByIdApprove = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/support-access/grants/${id}/approve`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postSupportAccessGrantsByIdAssume = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/support-access/grants/${id}/assume`,
      },
      { apiName: this.apiName, ...config },
    );

  postSupportAccessGrantsByIdRevoke = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/support-access/grants/${id}/revoke`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformSupportAccessGrants = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: '/api/app/platform/support-access/grants' },
      { apiName: this.apiName, ...config },
    );
}
