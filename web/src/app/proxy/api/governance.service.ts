import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class GovernanceService {
  private restService = inject(RestService);
  apiName = 'default';

  getRetentionPolicies = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/retention-policies',
      },
      { apiName: this.apiName, ...config },
    );

  postRetentionCleanupDocuments = (asOfUtc?: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/retention/cleanup-documents',
        params: { asOfUtc },
      },
      { apiName: this.apiName, ...config },
    );

  putRetentionPolicies = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'PUT',
        url: '/api/app/retention-policies',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
