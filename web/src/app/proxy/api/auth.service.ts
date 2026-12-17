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
        url: `/api/v1/auth/sessions/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getAuthMemberships = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/auth/memberships',
      },
      { apiName: this.apiName, ...config },
    );

  getAuthSessions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/auth/sessions',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthLogin = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/login',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthLogout = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/logout',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthMfaEnroll = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/mfa/enroll',
      },
      { apiName: this.apiName, ...config },
    );

  postAuthMfaVerify = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/mfa/verify',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRecoveryConfirm = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/recovery/confirm',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRecoveryRequest = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/recovery/request',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthRefresh = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/refresh',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postAuthSessionTenant = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/auth/session/tenant',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
