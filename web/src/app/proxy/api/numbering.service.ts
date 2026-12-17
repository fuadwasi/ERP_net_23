import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class NumberingService {
  private restService = inject(RestService);
  apiName = 'default';

  getNumberingSequences = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/v1/numbering/sequences',
      },
      { apiName: this.apiName, ...config },
    );

  getNumberingSequencesByIdAllocations = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/numbering/sequences/${id}/allocations`,
      },
      { apiName: this.apiName, ...config },
    );

  postNumberingSequences = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/numbering/sequences',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postNumberingSequencesByIdAllocate = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/numbering/sequences/${id}/allocate`,
      },
      { apiName: this.apiName, ...config },
    );

  postNumberingSequencesByIdAllocationsByAllocationIdVoid = (
    id: string,
    allocationId: string,
    req?: any,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/numbering/sequences/${id}/allocations/${allocationId}/void`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
