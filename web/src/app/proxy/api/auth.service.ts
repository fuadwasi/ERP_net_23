import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private restService = inject(RestService);
  apiName = 'default';

  deleteAuthSessionsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'DELETE',
        url: `/connect/sessions/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getAuthMemberships = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/connect/memberships',
      },
      { apiName: this.apiName, ...config },
    );

  getAuthSessions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/connect/sessions',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthLogin = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/token',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthLogout = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/logout',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthMfaEnroll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/mfa/enroll',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthMfaVerify = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/mfa/verify',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRecoveryConfirm = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/recovery/confirm',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRecoveryRequest = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/recovery/request',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRefresh = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/token',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthSessionTenant = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/connect/session/tenant',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
