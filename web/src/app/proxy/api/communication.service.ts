import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class CommunicationService {
  private restService = inject(RestService);
  apiName = 'default';

  getCommunicationsTemplates = (templateKey?: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/communications/templates',
        params: { templateKey },
      },
      { apiName: this.apiName, ...config },
    );

  getEmailProviders = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/email/providers',
      },
      { apiName: this.apiName, ...config },
    );

  getEmailQueue = (
    status?: string,
    page: number = 1,
    pageSize: number = 20,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/email-queue',
        params: { status, page, pageSize },
      },
      { apiName: this.apiName, ...config },
    );

  getEmailQueueById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/email-queue/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getEmailQueueByIdAttempts = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/email-queue/${id}/attempts`,
      },
      { apiName: this.apiName, ...config },
    );

  getEmailQueueSuppressions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/email-queue/suppressions',
      },
      { apiName: this.apiName, ...config },
    );

  postCommunicationsEnqueue = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/communications/enqueue',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postCommunicationsTemplates = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/communications/templates',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postCommunicationsTemplatesByIdPublish = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/communications/templates/${id}/publish`,
      },
      { apiName: this.apiName, ...config },
    );

  postEmailProviders = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/email/providers',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postEmailQueueByIdCancel = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/email-queue/${id}/cancel`,
      },
      { apiName: this.apiName, ...config },
    );

  postEmailQueueByIdRetry = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/email-queue/${id}/retry`,
      },
      { apiName: this.apiName, ...config },
    );

  postEmailQueueSuppressions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/email-queue/suppressions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postEmailTest = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/email/test',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
