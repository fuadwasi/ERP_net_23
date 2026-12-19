import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AuthorizationService {
  private restService = inject(RestService);
  apiName = 'default';

  deleteRolesAssignmentsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'DELETE',
        url: `/api/app/roles/assignments/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getApprovalLimits = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/approval-limits',
      },
      { apiName: this.apiName, ...config },
    );

  getDelegations = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/delegations',
      },
      { apiName: this.apiName, ...config },
    );

  getPermissions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/permissions',
      },
      { apiName: this.apiName, ...config },
    );

  getRoles = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/roles',
      },
      { apiName: this.apiName, ...config },
    );

  getRolesAssignments = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/roles/assignments',
      },
      { apiName: this.apiName, ...config },
    );

  postApprovalLimits = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/approval-limits',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postDataAccessPolicies = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/data-access-policies',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postDelegations = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/delegations',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postRoles = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/roles',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postRolesAssignments = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/roles/assignments',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putRolesById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/roles/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );

  deleteRolesById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'DELETE', url: `/api/app/roles/${id}` },
      { apiName: this.apiName, ...config },
    );

  deleteApprovalLimitsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'DELETE', url: `/api/app/approval-limits/${id}` },
      { apiName: this.apiName, ...config },
    );

  postDelegationsByIdRevoke = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'POST', url: `/api/app/delegations/${id}/revoke` },
      { apiName: this.apiName, ...config },
    );

  getDataAccessPolicies = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: '/api/app/data-access-policies' },
      { apiName: this.apiName, ...config },
    );

  getRolesByIdPermissions = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: `/api/app/roles/${id}/permissions` },
      { apiName: this.apiName, ...config },
    );

  putApprovalLimitsById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/approval-limits/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );

  putDataAccessPoliciesById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/data-access-policies/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );

  deleteDataAccessPoliciesById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'DELETE', url: `/api/app/data-access-policies/${id}` },
      { apiName: this.apiName, ...config },
    );

  putDelegationsById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/delegations/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );
}
