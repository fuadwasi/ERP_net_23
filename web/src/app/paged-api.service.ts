import { Rest, RestService } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

/** Thin wrapper used by admin tables that use the server-side paging middleware. */
@Injectable({ providedIn: 'root' })
export class PagedApiService {
  private readonly restService = inject(RestService);
  private readonly apiName = 'default';

  get = (url: string, params?: Record<string, any>, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url, params },
      { apiName: this.apiName, ...config },
    );
}
