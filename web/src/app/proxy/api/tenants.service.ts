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
        url: `/api/app/tenants/current/legal-document-requirements/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformAudit = (
    page: number = 1,
    pageSize: number = 20,
    action?: string,
    actorUserId?: string,
    outcome?: string,
    fromUtc?: string,
    toUtc?: string,
    search?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/platform/audit',
        params: { page, pageSize, action, actorUserId, outcome, fromUtc, toUtc, search },
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenants = (
    page: number = 1,
    pageSize: number = 20,
    search?: string,
    status?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/platform/tenants',
        params: { page, pageSize, search, status },
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenantsByIdUsage = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/platform/tenants/${id}/usage`,
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenantsByIdDomains = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/platform/tenants/${id}/domains`,
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformTenantsByIdUsers = (
    id: string,
    page: number = 1,
    pageSize: number = 20,
    search?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/platform/tenants/${id}/users`,
        params: { page, pageSize, search },
      },
      { apiName: this.apiName, ...config },
    );

  getPlatformPlans = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/platform/plans',
      },
      { apiName: this.apiName, ...config },
    );

  postPlatformPlans = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/platform/plans',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putPlatformPlansById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: `/api/app/platform/plans/${id}`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postPlatformPlansByIdActivate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/platform/plans/${id}/activate`,
      },
      { apiName: this.apiName, ...config },
    );

  postPlatformPlansByIdDeactivate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/platform/plans/${id}/deactivate`,
      },
      { apiName: this.apiName, ...config },
    );

  getTenantsCurrentLegalDocumentRequirements = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/tenants/current/legal-document-requirements',
      },
      { apiName: this.apiName, ...config },
    );

  getTenantsCurrentUsage = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/tenants/current/usage',
      },
      { apiName: this.apiName, ...config },
    );

  postTenants = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/tenants',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdDomains = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/tenants/${id}/domains`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdProvision = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/tenants/${id}/provision`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdReactivate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/tenants/${id}/reactivate`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdRetire = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/tenants/${id}/retire`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsByIdSuspend = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/tenants/${id}/suspend`,
      },
      { apiName: this.apiName, ...config },
    );

  postTenantsCurrentLegalDocumentRequirements = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/tenants/current/legal-document-requirements',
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
        url: `/api/app/tenants/current/legal-document-requirements/${id}`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
