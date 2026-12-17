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
        url: `/api/v1/roles/assignments/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getApprovalLimits = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/approval-limits',
      },
      { apiName: this.apiName, ...config },
    );

  getDelegations = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/delegations',
      },
      { apiName: this.apiName, ...config },
    );

  getPermissions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/permissions',
      },
      { apiName: this.apiName, ...config },
    );

  getRoles = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/roles',
      },
      { apiName: this.apiName, ...config },
    );

  getRolesAssignments = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/roles/assignments',
      },
      { apiName: this.apiName, ...config },
    );

  postApprovalLimits = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/approval-limits',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postDataAccessPolicies = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/data-access-policies',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postDelegations = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/delegations',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postRoles = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/roles',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postRolesAssignments = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/roles/assignments',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
