import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private restService = inject(RestService);
  apiName = 'default';

  getUsers = (
    page: number = 1,
    pageSize: number = 20,
    search?: string,
    status?: string,
    roleCode?: string,
    orgUnitId?: string,
    sortBy?: string,
    sortDir?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/users',
        params: { page, pageSize, search, status, roleCode, orgUnitId, sortBy, sortDir },
      },
      { apiName: this.apiName, ...config },
    );

  postInvitations = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/invitations',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postInvitationsAccept = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/invitations/accept',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postInvitationsByIdResend = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/invitations/${id}/resend`,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdDisable = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/users/${id}/disable`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdReactivate = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/users/${id}/reactivate`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdSuspend = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/users/${id}/suspend`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdTerminate = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/users/${id}/terminate`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putUsersMePreferences = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/app/users/me/preferences',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  getInvitations = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: '/api/app/invitations' },
      { apiName: this.apiName, ...config },
    );

  postInvitationsByIdCancel = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'POST', url: `/api/app/invitations/${id}/cancel` },
      { apiName: this.apiName, ...config },
    );

}
