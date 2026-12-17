import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class JobsService {
  private restService = inject(RestService);
  apiName = 'default';

  getJobs = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/jobs/',
      },
      { apiName: this.apiName, ...config },
    );

  getJobsByIdExecutions = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/jobs/${id}/executions`,
      },
      { apiName: this.apiName, ...config },
    );

  postJobs = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/jobs/',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postJobsByIdCancel = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/jobs/${id}/cancel`,
      },
      { apiName: this.apiName, ...config },
    );

  postJobsByIdExecute = (id: string, transientFailure?: boolean, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/jobs/${id}/execute`,
        params: { transientFailure },
      },
      { apiName: this.apiName, ...config },
    );
}
