import { Rest, RestService } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';
import { PagedApiService } from '../../paged-api.service';

@Injectable({ providedIn: 'root' })
export class CrmService {
  private readonly rest = inject(RestService);
  private readonly paged = inject(PagedApiService);
  private readonly apiName = 'default';

  private request<T = any>(
    method: string,
    url: string,
    body?: any,
    params?: any,
    config?: Partial<Rest.Config>,
  ) {
    return this.rest.request<any, T>(
      { method, url, body, params },
      { apiName: this.apiName, ...config },
    );
  }

  getCustomers = (search?: string) =>
    this.request('GET', '/api/app/crm/customers', undefined, { search });
  postAdminCustomer = (body: any) => this.request('POST', '/api/app/crm/admin/customers', body);
  putAdminCustomer = (id: string, body: any) =>
    this.request('PUT', `/api/app/crm/admin/customers/${id}`, body);
  deleteAdminCustomer = (id: string) =>
    this.request('DELETE', `/api/app/crm/admin/customers/${id}`);
  getProducts = (search?: string, priceList?: string) =>
    this.request('GET', '/api/app/crm/products', undefined, { search, priceList });
  postAdminProduct = (body: any) => this.request('POST', '/api/app/crm/admin/products', body);
  putAdminProduct = (id: string, body: any) =>
    this.request('PUT', `/api/app/crm/admin/products/${id}`, body);
  deleteAdminProduct = (id: string) => this.request('DELETE', `/api/app/crm/admin/products/${id}`);
  getPriceLists = (search?: string) =>
    this.request('GET', '/api/app/crm/price-lists', undefined, { search });
  postAdminPriceList = (body: any) => this.request('POST', '/api/app/crm/admin/price-lists', body);
  putAdminPriceList = (id: string, body: any) =>
    this.request('PUT', `/api/app/crm/admin/price-lists/${id}`, body);
  deleteAdminPriceList = (id: string) =>
    this.request('DELETE', `/api/app/crm/admin/price-lists/${id}`);
  getPriceListItems = (priceListId?: string) =>
    this.request('GET', '/api/app/crm/price-list-items', undefined, { priceListId });
  postAdminPriceListItem = (body: any) =>
    this.request('POST', '/api/app/crm/admin/price-list-items', body);
  putAdminPriceListItem = (id: string, body: any) =>
    this.request('PUT', `/api/app/crm/admin/price-list-items/${id}`, body);
  deleteAdminPriceListItem = (id: string) =>
    this.request('DELETE', `/api/app/crm/admin/price-list-items/${id}`);
  getSalespeople = (search?: string) =>
    this.request('GET', '/api/app/crm/salespeople', undefined, { search });
  postAdminSalesperson = (body: any) =>
    this.request('POST', '/api/app/crm/admin/salespeople', body);
  putAdminSalesperson = (id: string, body: any) =>
    this.request('PUT', `/api/app/crm/admin/salespeople/${id}`, body);
  deleteAdminSalesperson = (id: string) =>
    this.request('DELETE', `/api/app/crm/admin/salespeople/${id}`);
  getSettings = () => this.request('GET', '/api/app/crm/admin/settings');
  putSettings = (body: any) => this.request('PUT', '/api/app/crm/admin/settings', body);
  postDemoData = (profile: string, reset = false) =>
    this.request('POST', '/api/app/crm/admin/demo-data', { profile, reset });

  getDeals = (params?: Record<string, any>) => this.paged.get('/api/app/crm/deals', params);
  postDeal = (body: any) => this.request('POST', '/api/app/crm/deals', body);
  getDeal = (id: string) => this.request('GET', `/api/app/crm/deals/${id}`);
  updateDeal = (id: string, body: any) => this.request('PATCH', `/api/app/crm/deals/${id}`, body);
  markDealLost = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/deals/${id}/mark-lost`, body);
  reassignDeal = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/deals/${id}/reassign`, body);
  getDealQuotations = (id: string) => this.request('GET', `/api/app/crm/deals/${id}/quotations`);
  getDealAudit = (id: string) => this.request('GET', `/api/app/crm/deals/${id}/audit`);

  createQuotation = (dealId: string) =>
    this.request('POST', `/api/app/crm/deals/${dealId}/quotations`, {});
  getQuotations = (params?: Record<string, any>) =>
    this.paged.get('/api/app/crm/quotations', params);
  getExpiringQuotations = (days?: number) =>
    this.request('GET', '/api/app/crm/quotations/expiring', undefined, { days });
  getQuotation = (id: string) => this.request('GET', `/api/app/crm/quotations/${id}`);
  addLine = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/quotations/${id}/lines`, body);
  updateLine = (id: string, lineId: string, body: any) =>
    this.request('PATCH', `/api/app/crm/quotations/${id}/lines/${lineId}`, body);
  deleteLine = (id: string, lineId: string) =>
    this.request('DELETE', `/api/app/crm/quotations/${id}/lines/${lineId}`);
  refreshPrices = (id: string, apply: boolean) =>
    this.request('POST', `/api/app/crm/quotations/${id}/refresh-prices`, {}, { apply });
  submitApproval = (id: string, comment?: string) =>
    this.request('POST', `/api/app/crm/quotations/${id}/submit-for-approval`, { comment });
  approve = (id: string, body: any, key?: string) =>
    this.request(
      'POST',
      `/api/app/crm/quotations/${id}/approve`,
      body,
      key ? { idempotencyKey: key } : undefined,
    );
  rejectApproval = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/quotations/${id}/reject-approval`, body);
  send = (id: string, key?: string) =>
    this.request(
      'POST',
      `/api/app/crm/quotations/${id}/send`,
      {},
      key ? { idempotencyKey: key } : undefined,
    );
  accept = (id: string, body: any, key?: string) =>
    this.request(
      'POST',
      `/api/app/crm/quotations/${id}/accept`,
      body,
      key ? { idempotencyKey: key } : undefined,
    );
  reject = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/quotations/${id}/reject`, body);
  withdraw = (id: string, body: any) =>
    this.request('POST', `/api/app/crm/quotations/${id}/withdraw`, body);
  discard = (id: string) => this.request('POST', `/api/app/crm/quotations/${id}/discard`, {});
  createVersion = (id: string) =>
    this.request('POST', `/api/app/crm/quotations/${id}/create-version`, {});
  getQuotationAudit = (id: string) => this.request('GET', `/api/app/crm/quotations/${id}/audit`);
  getQuotationPdf = (id: string) =>
    this.request<Blob>('GET', `/api/app/crm/quotations/${id}/pdf`, undefined, undefined, {
      responseType: 'blob' as any,
    });

  getPendingApprovals = () => this.request('GET', '/api/app/crm/approvals/pending');
  getDirectorDashboard = (month?: string) =>
    this.request('GET', '/api/app/crm/dashboard/director', undefined, { month });
  getDirectorDrill = (metric: string, month?: string) =>
    this.request('GET', '/api/app/crm/dashboard/director/drill', undefined, { metric, month });
}
