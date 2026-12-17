import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class TenantsService {
  private restService = inject(RestService);
  apiName = 'default';

  deleteTenantsCurrentLegalDocumentRequirementsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'DELETE',
        url: `/api/v1/tenants/current/legal-document-requirements/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformAudit = (limit: number = 200, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/platform/audit',
        params: { limit },
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenants = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/platform/tenants',
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenantsByIdUsage = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/platform/tenants/${id}/usage`,
      },
      { apiName: this.apiName, ...config },
    );

  getTenantsCurrentLegalDocumentRequirements = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/tenants/current/legal-document-requirements',
      },
      { apiName: this.apiName, ...config },
    );

  getTenantsCurrentUsage = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/tenants/current/usage',
      },
      { apiName: this.apiName, ...config },
    );

  postTenants = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/tenants',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdDomains = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/tenants/${id}/domains`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdProvision = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/tenants/${id}/provision`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdReactivate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/tenants/${id}/reactivate`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdRetire = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/tenants/${id}/retire`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdSuspend = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/tenants/${id}/suspend`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsCurrentLegalDocumentRequirements = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/tenants/current/legal-document-requirements',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putTenantsCurrentLegalDocumentRequirementsById = (
    id: string,
    req: any,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: `/api/v1/tenants/current/legal-document-requirements/${id}`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
