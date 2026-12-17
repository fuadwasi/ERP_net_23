import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class DocumentsService {
  private restService = inject(RestService);
  apiName = 'default';

  deleteDocumentsById = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'DELETE',
        url: `/api/app/documents/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getDocuments = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/documents/',
      },
      { apiName: this.apiName, ...config },
    );

  getDocumentsByIdDownload = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/documents/${id}/download`,
      },
      { apiName: this.apiName, ...config },
    );

  getDocumentsByIdVersions = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: `/api/app/documents/${id}/versions`,
      },
      { apiName: this.apiName, ...config },
    );

  postDocuments = (form: FormData, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/documents/',
        body: form,
      },
      { apiName: this.apiName, ...config },
    );

  postDocumentsByIdLegalHold = (id: string, req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/documents/${id}/legal-hold`,
        body: req,
      },
      { apiName: this.apiName, ...config },
    );
}
