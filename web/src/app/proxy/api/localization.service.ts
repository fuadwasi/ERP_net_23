import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class LocalizationService {
  private restService = inject(RestService);
  apiName = 'default';

  getLocalizationCheck = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/localization/check',
      },
      { apiName: this.apiName, ...config },
    );

  getLocalizationResolve = (
    key: string,
    module?: string,
    locale?: string,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/localization/resolve',
        params: { key, module, locale },
      },
      { apiName: this.apiName, ...config },
    );

  getLocalizationResources = (
    module?: string,
    locale?: string,
    page?: number,
    pageSize?: number,
    config?: Partial<Rest.Config>,
  ) =>
    this.restService.request<any, any>(
      {
        method: 'GET',
        url: '/api/app/localization/resources',
        params: { module, locale, page, pageSize },
      },
      { apiName: this.apiName, ...config },
    );

  postLocalizationPdf = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/localization/pdf',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLocalizationPhoneNormalize = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/localization/phone/normalize',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLocalizationResources = (req: any, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: '/api/app/localization/resources',
        body: req,
      },
      { apiName: this.apiName, ...config },
    );

  postLocalizationResourcesByIdPublish = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/localization/resources/${id}/publish`,
      },
      { apiName: this.apiName, ...config },
    );

  postLocalizationResourcesByIdRetire = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, any>(
      {
        method: 'POST',
        url: `/api/app/localization/resources/${id}/retire`,
      },
      { apiName: this.apiName, ...config },
    );
}
