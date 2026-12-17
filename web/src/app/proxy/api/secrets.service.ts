import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class SecretsService {
  private restService = inject(RestService);
  apiName = 'default';

  getSecrets = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/secrets/',
      },
      { apiName: this.apiName, ...config },
    );

  postSecrets = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/secrets/',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postSecretsByIdRotate = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/secrets/${id}/rotate`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
