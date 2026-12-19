import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class PlatformAdminService {
  private restService = inject(RestService);
  apiName = 'default';

  private req = (
    method: string,
    url: string,
    body?: any,
    params?: any,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      { method, url, body, params },
      { apiName: this.apiName, ...config },
    );

  getCountries = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/countries', undefined, undefined, config);
  getStates = (countryId: string, config?: Partial<Rest.Config>) =>
    this.req('GET', `/api/app/countries/${countryId}/states`, undefined, undefined, config);
  getLanguages = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/languages', undefined, undefined, config);
  postPlatformLanguages = (req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', '/api/app/platform/localization/languages', req, undefined, config);
  getPlatformLocalizationMatrix = (tenantId?: string, config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/platform/localization/matrix', undefined, { tenantId }, config);
  putPlatformLocalizationResource = (req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', '/api/app/platform/localization/resources', req, undefined, config);
  getTenantLocalizationMatrix = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/localization/admin/matrix', undefined, undefined, config);
  putTenantLocalizationResource = (req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', '/api/app/localization/admin/resources', req, undefined, config);

  getMfaCodes = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/platform/mfa-codes', undefined, undefined, config);
  postMfaCode = (req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', '/api/app/platform/mfa-codes', req, undefined, config);
  deleteMfaCode = (id: string, config?: Partial<Rest.Config>) =>
    this.req('DELETE', `/api/app/platform/mfa-codes/${id}`, undefined, undefined, config);

  updatePlatformUser = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', `/api/app/platform/users/${id}`, req, undefined, config);
  resetPlatformUserPassword = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/platform/users/${id}/reset-password`, req, undefined, config);
  setPlatformUserMfa = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/platform/users/${id}/mfa`, req, undefined, config);

  updateTenantUser = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', `/api/app/users/${id}`, req, undefined, config);
  resetTenantUserPassword = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/users/${id}/reset-password`, req, undefined, config);
  setTenantUserMfa = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/users/${id}/mfa`, req, undefined, config);

  getTenantDetail = (id: string, config?: Partial<Rest.Config>) =>
    this.req('GET', `/api/app/platform/tenants/${id}/detail`, undefined, undefined, config);
  deleteTenantDomain = (tenantId: string, domainId: string, config?: Partial<Rest.Config>) =>
    this.req(
      'DELETE',
      `/api/app/platform/tenants/${tenantId}/domains/${domainId}`,
      undefined,
      undefined,
      config,
    );
  getTenantAddresses = (tenantId: string, config?: Partial<Rest.Config>) =>
    this.req(
      'GET',
      `/api/app/platform/tenants/${tenantId}/addresses`,
      undefined,
      undefined,
      config,
    );
  savePlatformAddress = (req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', '/api/app/platform/addresses', req, undefined, config);
  deletePlatformAddress = (id: string, config?: Partial<Rest.Config>) =>
    this.req('DELETE', `/api/app/platform/addresses/${id}`, undefined, undefined, config);
  saveTenantAddress = (req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', '/api/app/addresses', req, undefined, config);
  deleteTenantAddress = (id: string, config?: Partial<Rest.Config>) =>
    this.req('DELETE', `/api/app/addresses/${id}`, undefined, undefined, config);

  getPlatformEventLogs = (
    limit = 500,
    page?: number,
    pageSize?: number,
    severity?: string,
    fromUtc?: string,
    toUtc?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.req(
      'GET',
      '/api/app/platform/event-logs',
      undefined,
      { limit, page, pageSize, severity, fromUtc, toUtc },
      config,
    );
  getTenantEventLogs = (
    limit = 500,
    page?: number,
    pageSize?: number,
    severity?: string,
    fromUtc?: string,
    toUtc?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.req(
      'GET',
      '/api/app/event-logs',
      undefined,
      { limit, page, pageSize, severity, fromUtc, toUtc },
      config,
    );
  getPlatformEventLog = (id: string, config?: Partial<Rest.Config>) =>
    this.req('GET', `/api/app/platform/event-logs/${id}`, undefined, undefined, config);
  getTenantEventLog = (id: string, config?: Partial<Rest.Config>) =>
    this.req('GET', `/api/app/event-logs/${id}`, undefined, undefined, config);
  updateMyProfile = (req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', '/api/app/users/me/profile', req, undefined, config);
  changeMyPassword = (req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', '/api/app/users/me/change-password', req, undefined, config);
  getTenantCompanyProfile = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/tenants/current/profile', undefined, undefined, config);
  updateTenantCompanyProfile = (req: any, config?: Partial<Rest.Config>) =>
    this.req('PUT', '/api/app/tenants/current/profile', req, undefined, config);
  getTenantCompanyDomains = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/tenants/current/domains', undefined, undefined, config);
  getTenantCompanyAddresses = (config?: Partial<Rest.Config>) =>
    this.req('GET', '/api/app/addresses', undefined, undefined, config);
  getTenantUserProfile = (id: string, config?: Partial<Rest.Config>) =>
    this.req('GET', `/api/app/users/${id}/profile`, undefined, undefined, config);
  postUserCareerEvent = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/users/${id}/career-events`, req, undefined, config);
  postUserAttendance = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/users/${id}/attendance`, req, undefined, config);
  postUserLeaveRequest = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.req('POST', `/api/app/users/${id}/leave-requests`, req, undefined, config);
}
