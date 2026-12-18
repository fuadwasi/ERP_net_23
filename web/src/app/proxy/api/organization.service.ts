import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class OrganizationService {
  private restService = inject(RestService);
  apiName = 'default';

  deleteOrgUnitsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'DELETE',
        url: `/api/app/org/units/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getOrgEmployeesByReferenceAssignment = (
    reference: string,
    asOf?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/org/employees/${reference}/assignment`,
        params: { asOf },
      },
      { apiName: this.apiName, ...config },
    );

  getOrgEmployeesByReferenceAssignments = (reference: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/org/employees/${reference}/assignments`,
      },
      { apiName: this.apiName, ...config },
    );

  getOrgEmployeesByReferenceReporting = (
    reference: string,
    asOf?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/org/employees/${reference}/reporting`,
        params: { asOf },
      },
      { apiName: this.apiName, ...config },
    );

  getOrgPositions = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/org/positions',
      },
      { apiName: this.apiName, ...config },
    );

  getOrgUnits = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/org/units',
      },
      { apiName: this.apiName, ...config },
    );

  postOrgPositions = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/org/positions',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postOrgReporting = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/org/reporting',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postOrgTransfers = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/org/transfers',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postOrgUnits = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/org/units',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  putOrgUnitsById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/org/units/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );

  putOrgPositionsById = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/org/positions/${id}`, body: req },
      { apiName: this.apiName, ...config },
    );

  deleteOrgPositionsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'DELETE', url: `/api/app/org/positions/${id}` },
      { apiName: this.apiName, ...config },
    );

  getOrgReporting = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'GET', url: '/api/app/org/reporting' },
      { apiName: this.apiName, ...config },
    );

  putOrgReportingByIdEnd = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'PUT', url: `/api/app/org/reporting/${id}/end`, body: req },
      { apiName: this.apiName, ...config },
    );

  deleteOrgReportingById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      { method: 'DELETE', url: `/api/app/org/reporting/${id}` },
      { apiName: this.apiName, ...config },
    );
}
