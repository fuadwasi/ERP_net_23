import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AuditService {
  private restService = inject(RestService);
  apiName = 'default';

  getAudit = (
    page: number = 1,
    pageSize: number = 20,
    action?: string,
    actorUserId?: string,
    outcome?: string,
    fromUtc?: string,
    toUtc?: string,
    search?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/audit/',
        params: { page, pageSize, action, actorUserId, outcome, fromUtc, toUtc, search },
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
