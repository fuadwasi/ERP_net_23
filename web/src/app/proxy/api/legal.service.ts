import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class LegalService {
  private restService = inject(RestService);
  apiName = 'default';

  getLegalCalendars = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/calendars',
      },
      { apiName: this.apiName, ...config },
    );

  getLegalCalendarsByIdHolidays = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: `/api/app/legal/calendars/${id}/holidays` },
      { apiName: this.apiName, ...config },
    );

  getLegalCalendarsResolve = (asOf: string, locale?: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/calendars/resolve',
        params: { asOf, locale },
      },
      { apiName: this.apiName, ...config },
    );

  getLegalRuleSets = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/rule-sets',
      },
      { apiName: this.apiName, ...config },
    );

  getLegalRuleSetsByIdVersions = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/legal/rule-sets/${id}/versions`,
      },
      { apiName: this.apiName, ...config },
    );

  getLegalRulesResolve = (key: string, asOf: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/rules/resolve',
        params: { key, asOf },
      },
      { apiName: this.apiName, ...config },
    );

  getLegalSignoffs = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/signoffs',
      },
      { apiName: this.apiName, ...config },
    );

  getLegalTemplates = (templateKey?: string, locale?: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/legal/templates',
        params: { templateKey, locale },
      },
      { apiName: this.apiName, ...config },
    );

  postLegalCalendars = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/calendars',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalCalendarsByIdApprove = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/legal/calendars/${id}/approve`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalRuleSets = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/rule-sets',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalRuleSetsByIdVersions = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/legal/rule-sets/${id}/versions`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalRuleVersionsByIdApprove = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/legal/rule-versions/${id}/approve`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalRuleVersionsByIdRetire = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/legal/rule-versions/${id}/retire`,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalSignoffs = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/signoffs',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalTemplates = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/templates',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalTemplatesByIdApprove = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/legal/templates/${id}/approve`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalTemplatesRender = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/templates/render',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLegalTenantPolicyValidate = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/legal/tenant-policy/validate',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
