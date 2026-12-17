import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AuditService {
  private restService = inject(RestService);
  apiName = 'default';

  getAudit = (page: number = 1, pageSize: number = 20, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/audit/',
        params: { page, pageSize },
      },
      { apiName: this.apiName, ...config },
    );

  getAuditVerify = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/audit/verify',
      },
      { apiName: this.apiName, ...config },
    );
}
