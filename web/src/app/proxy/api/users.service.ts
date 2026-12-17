import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private restService = inject(RestService);
  apiName = 'default';

  getUsers = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/users',
      },
      { apiName: this.apiName, ...config },
    );

  postInvitations = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/invitations',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postInvitationsAccept = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/invitations/accept',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postInvitationsByIdResend = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/invitations/${id}/resend`,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdDisable = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/users/${id}/disable`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdReactivate = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/users/${id}/reactivate`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdSuspend = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/users/${id}/suspend`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postUsersByIdTerminate = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/users/${id}/terminate`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putUsersMePreferences = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/v1/users/me/preferences',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
