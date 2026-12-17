import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class WorkflowService {
  private restService = inject(RestService);
  apiName = 'default';

  getWorkflowDefinitions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/workflow/definitions',
      },
      { apiName: this.apiName, ...config },
    );

  getWorkflowInstances = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/workflow/instances',
      },
      { apiName: this.apiName, ...config },
    );

  getWorkflowInstancesById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/workflow/instances/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowDefinitions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/workflow/definitions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowInstances = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/workflow/instances',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowInstancesByIdApprove = (id: string, req?: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/workflow/instances/${id}/approve`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowInstancesByIdCancel = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/workflow/instances/${id}/cancel`,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowInstancesByIdReject = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/workflow/instances/${id}/reject`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowInstancesByIdResubmit = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/workflow/instances/${id}/resubmit`,
      },
      { apiName: this.apiName, ...config },
    );

  postWorkflowSimulate = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/workflow/simulate',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
