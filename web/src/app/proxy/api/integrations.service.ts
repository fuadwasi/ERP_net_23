import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class IntegrationsService {
  private restService = inject(RestService);
  apiName = 'default';

  getApiClients = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/api-clients',
      },
      { apiName: this.apiName, ...config },
    );

  getEntitlements = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/entitlements',
      },
      { apiName: this.apiName, ...config },
    );

  getNotifications = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/notifications',
      },
      { apiName: this.apiName, ...config },
    );

  getSearch = (q?: string, limit: number = 20, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/search',
        params: { q, limit },
      },
      { apiName: this.apiName, ...config },
    );

  getWebhookSubscriptions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/webhook-subscriptions',
      },
      { apiName: this.apiName, ...config },
    );

  getWebhookSubscriptionsByIdDeliveries = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/webhook-subscriptions/${id}/deliveries`,
      },
      { apiName: this.apiName, ...config },
    );

  postApiClients = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/api-clients',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postApiClientsAuthenticate = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/api-clients/authenticate',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postApiClientsByIdRotate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/api-clients/${id}/rotate`,
      },
      { apiName: this.apiName, ...config },
    );

  postNotifications = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/notifications',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postNotificationsByIdArchive = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/notifications/${id}/archive`,
      },
      { apiName: this.apiName, ...config },
    );

  postNotificationsByIdRead = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/notifications/${id}/read`,
      },
      { apiName: this.apiName, ...config },
    );

  postWebhookSubscriptions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/webhook-subscriptions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postWebhookSubscriptionsByIdDeliveries = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/webhook-subscriptions/${id}/deliveries`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putEntitlements = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/app/entitlements',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postApiClientsByIdRevoke = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'POST', url: `/api/app/api-clients/${id}/revoke` },
      { apiName: this.apiName, ...config },
    );
}
