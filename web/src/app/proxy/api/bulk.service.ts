import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class BulkService {
  private restService = inject(RestService);
  apiName = 'default';

  getExportsByIdDownload = (id: string, token: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/exports/${id}/download`,
        params: { token },
      },
      { apiName: this.apiName, ...config },
    );

  getImportsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/imports/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getImportsByIdErrors = (
    id: string,
    format?: string,
    locale?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/imports/${id}/errors`,
        params: { format, locale },
      },
      { apiName: this.apiName, ...config },
    );

  getImportsTemplatesByImportType = (
    importType: string,
    format?: string,
    locale?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/v1/imports/templates/${importType}`,
        params: { format, locale },
      },
      { apiName: this.apiName, ...config },
    );

  postExports = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/exports',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postImports = (form: FormData, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/v1/imports',
        body: form,
      },
      { apiName: this.apiName, ...config },
    );

  postImportsByIdCancel = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/v1/imports/${id}/cancel`,
      },
      { apiName: this.apiName, ...config },
    );
}
