import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { ApiService } from '../api.service';
import { ModulesService } from '../proxy/api/modules.service';
import { BulkService } from '../proxy/api/bulk.service';
import { CrmService } from '../proxy/api/crm.service';
import { crmGuard } from '../crm.guard';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';
import { CrmDealsComponent } from './crm-deals.component';
import { CrmDealDetailComponent } from './crm-deal-detail.component';
import { CrmApprovalsComponent } from './crm-approvals.component';
import { CrmDashboardComponent } from './crm-dashboard.component';
import { CrmReferenceComponent } from './crm-reference.component';

const sampleDeal = {
  id: 'deal-1',
  dealNumber: 'DEAL-1',
  customerId: 'cust-1',
  customerName: 'Mr Hasan',
  ownerSalespersonId: 'sp-1',
  ownerName: 'Rahim',
  ownerIsActive: true,
  title: 'Living room',
  expectedAmount: 80000,
  stage: 'Open',
  wonQuotationTotalAmount: null,
  variance: null,
  updatedAtUtc: '2026-12-18T10:00:00Z',
  lostReasonCode: null,
  lostReasonText: null,
};

function crmMock() {
  const call = vi.fn(() => of({}));
  const data = {
    customers: [{ id: 'cust-1', code: 'C1', name: 'Mr Hasan', city: 'Dhaka', isActive: true }],
    products: [{ id: 'prod-1', code: 'Sofa', name: 'Sofa 3-Seater' }],
    priceLists: [{ id: 'pl-1', code: 'ACME', name: 'Acme 2026', currency: 'BDT' }],
    items: [
      {
        id: 'item-1',
        priceListCode: 'ACME',
        productCode: 'Sofa',
        productName: 'Sofa 3-Seater',
        version: 1,
        unitPrice: 60000,
      },
    ],
    salespeople: [{ id: 'sp-1', code: 'Rahim', displayName: 'Rahim', isActive: true }],
    quotation: {
      id: 'q-1',
      dealId: 'deal-1',
      versionNumber: 1,
      status: 'Draft',
      approvalStatus: 'NotRequired',
      lastApprovalInvalidated: false,
      totalAmount: 60000,
      contentHash: 'H1',
      validUntilUtc: null,
      lines: [
        {
          id: 'l-1',
          productCodeSnapshot: 'SOFA',
          productNameSnapshot: 'Sofa',
          priceListVersion: 1,
          quantity: 1,
          unitPriceSnapshot: 60000,
          lineTotal: 60000,
        },
      ],
      warnings: [],
    },
    dashboard: {
      month: '2026-12',
      dealsWonCount: 7,
      totalWonValue: 420000,
      acceptedCount: 7,
      sentCount: 18,
      acceptedOfSent: '7 of 18',
      outstandingPipeline: 50000,
      needsReassignment: 1,
      lostByReason: { PriceTooHigh: 2 },
    },
  };
  return {
    data,
    getCustomers: vi.fn(() => of(data.customers)),
    postAdminCustomer: vi.fn(() => of({})),
    putAdminCustomer: call,
    deleteAdminCustomer: call,
    getProducts: vi.fn(() => of(data.products)),
    postAdminProduct: vi.fn(() => of({})),
    putAdminProduct: call,
    deleteAdminProduct: call,
    getPriceLists: vi.fn(() => of(data.priceLists)),
    postAdminPriceList: vi.fn(() => of({})),
    putAdminPriceList: call,
    deleteAdminPriceList: call,
    getPriceListItems: vi.fn(() => of(data.items)),
    postAdminPriceListItem: vi.fn(() => of({})),
    putAdminPriceListItem: call,
    deleteAdminPriceListItem: call,
    getSalespeople: vi.fn(() => of(data.salespeople)),
    postAdminSalesperson: vi.fn(() => of({})),
    putAdminSalesperson: call,
    deleteAdminSalesperson: call,
    getSettings: vi.fn(() =>
      of({
        approvalThreshold: 100000,
        validityDays: 15,
        expiringSoonDays: 3,
        idempotencyLifetimeDays: 30,
        pdfTermsText: '',
        allowSelfApprovalForSoleDirector: false,
      }),
    ),
    putSettings: vi.fn(() => of({})),
    postDemoData: vi.fn(() => of({ alreadySeeded: false })),
    getDeals: vi.fn(() => of({ items: [sampleDeal], totalCount: 1 })),
    postDeal: vi.fn(() => of(sampleDeal)),
    getDeal: vi.fn(() => of(sampleDeal)),
    updateDeal: vi.fn(() => of(sampleDeal)),
    markDealLost: vi.fn(() => of({ ...sampleDeal, stage: 'Lost' })),
    reassignDeal: vi.fn(() => of(sampleDeal)),
    getDealQuotations: vi.fn(() =>
      of([
        {
          id: 'q-1',
          versionNumber: 1,
          status: 'Draft',
          approvalStatus: 'NotRequired',
          totalAmount: 60000,
          lastApprovalInvalidated: false,
        },
      ]),
    ),
    getDealAudit: vi.fn(() =>
      of([
        {
          id: 'a-1',
          action: 'crm.deal.create',
          actorUserId: 'u1',
          occurredAtUtc: '2026-12-18T10:00:00Z',
          detailsJson: '{}',
        },
      ]),
    ),
    createQuotation: vi.fn(() => of(data.quotation)),
    getQuotations: vi.fn(() => of({ items: [], totalCount: 0 })),
    getExpiringQuotations: vi.fn(() => of([])),
    getQuotation: vi.fn(() => of(data.quotation)),
    addLine: vi.fn(() => of(data.quotation)),
    updateLine: vi.fn(() => of(data.quotation)),
    deleteLine: vi.fn(() => of(data.quotation)),
    refreshPrices: vi.fn(() =>
      of({
        applied: true,
        totalBefore: 60000,
        totalAfter: 65000,
        differences: [
          {
            lineId: 'l-1',
            productName: 'Sofa',
            oldUnitPrice: 60000,
            newUnitPrice: 65000,
            oldLineTotal: 60000,
            newLineTotal: 65000,
          },
        ],
        quotation: data.quotation,
      }),
    ),
    submitApproval: vi.fn(() => of({ ...data.quotation, approvalStatus: 'Pending' })),
    approve: vi.fn(() => of({ ...data.quotation, approvalStatus: 'Approved' })),
    rejectApproval: vi.fn(() => of({ ...data.quotation, approvalStatus: 'Rejected' })),
    send: vi.fn(() => of({ ...data.quotation, status: 'Sent' })),
    accept: vi.fn(() => of({ ...data.quotation, status: 'Accepted' })),
    reject: vi.fn(() => of({ ...data.quotation, status: 'Rejected' })),
    withdraw: vi.fn(() => of({ ...data.quotation, status: 'Withdrawn' })),
    discard: vi.fn(() => of({ ...data.quotation, status: 'Cancelled' })),
    createVersion: vi.fn(() => of({ ...data.quotation, id: 'q-2', versionNumber: 2 })),
    getQuotationAudit: vi.fn(() =>
      of([
        {
          id: 'qa-1',
          action: 'crm.quotation.create',
          actorUserId: 'u1',
          occurredAtUtc: '2026-12-18T10:00:00Z',
          detailsJson: '{}',
        },
      ]),
    ),
    getQuotationPdf: vi.fn(() => of(new Blob(['pdf']))),
    getPendingApprovals: vi.fn(() =>
      of([{ ...data.quotation, dealNumber: 'DEAL-1', customerName: 'Mr Hasan' }]),
    ),
    getDirectorDashboard: vi.fn(() => of(data.dashboard)),
    getDirectorDrill: vi.fn(() =>
      of({
        metric: 'deals-won',
        items: [{ dealNumber: 'DEAL-1', totalAmount: 60000 }],
        totalCount: 1,
      }),
    ),
  };
}

describe('CRM formatting', () => {
  it('formats BDT with lakh grouping in English and Bangla', () => {
    expect(formatLakh(420000)).toBe('BDT 4,20,000');
    expect(formatLakh(100000.5)).toBe('BDT 1,00,000.50');
    expect(formatLakh(120000, 'bn-BD')).toContain('\u09F3');
    expect(formatLakh(120000, 'bn-BD')).toContain('\u09E7');
    expect(formatLakh('not-a-number')).toBe('BDT 0');
  });

  it('formats UTC to Asia/Dhaka and extracts API errors', () => {
    expect(formatDhaka('2026-12-01T10:00:00Z')).toContain('16:00');
    expect(formatDhaka(null)).toBe('-');
    expect(formatDhaka('bad-date')).toBe('bad-date');
    expect(formatDhaka('2026-12-01T10:00:00Z', 'bn-BD')).toContain('\u09E7');
    expect(errorMessage({ error: { message: 'Denied' } })).toBe('Denied');
    expect(errorMessage({ message: 'Failed' })).toBe('Failed');
    expect(errorMessage({})).toBe('Request failed');
  });
});

describe('crmGuard', () => {
  function setup(overrides: {
    enabled?: boolean;
    permissions?: string[];
    token?: string | null;
    tenantId?: string | null;
  }) {
    const api = {
      token: () => (overrides.token === undefined ? 'token' : overrides.token),
      user: () => ({ id: 'u1' }),
      tenantId: () => (overrides.tenantId === undefined ? 'tenant-1' : overrides.tenantId),
      getMyWorkspace: vi.fn(async () => ({
        permissions: overrides.permissions ?? ['crm.deals.read'],
      })),
    };
    const modules = {
      getModulesByModuleIdEnabled: vi.fn(() => of({ enabled: overrides.enabled ?? true })),
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: ApiService, useValue: api },
        { provide: ModulesService, useValue: modules },
      ],
    });
    return TestBed.inject(Router);
  }

  it('redirects unauthenticated, tenant-less, disabled-module, and unauthorized users', async () => {
    setup({ token: null });
    expect(
      await TestBed.runInInjectionContext(() => crmGuard({ data: {} } as any, {} as any)),
    ).toBeTruthy();
    TestBed.resetTestingModule();
    setup({ tenantId: null });
    expect(
      await TestBed.runInInjectionContext(() => crmGuard({ data: {} } as any, {} as any)),
    ).toBeTruthy();
    TestBed.resetTestingModule();
    setup({ enabled: false });
    expect(
      await TestBed.runInInjectionContext(() => crmGuard({ data: {} } as any, {} as any)),
    ).toBeTruthy();
    TestBed.resetTestingModule();
    setup({ permissions: ['users.read'] });
    expect(
      await TestBed.runInInjectionContext(() => crmGuard({ data: {} } as any, {} as any)),
    ).toBeTruthy();
    TestBed.resetTestingModule();
    setup({ permissions: ['crm.deals.read'] });
    expect(
      await TestBed.runInInjectionContext(() =>
        crmGuard({ data: { crmPermission: 'crm.dashboard.director' } } as any, {} as any),
      ),
    ).toBeTruthy();
    expect(
      await TestBed.runInInjectionContext(() =>
        crmGuard({ data: { crmPermission: 'crm.deals.read' } } as any, {} as any),
      ),
    ).toBe(true);
  });
});

describe('CRM components', () => {
  let crm: ReturnType<typeof crmMock>;
  beforeEach(() => {
    crm = crmMock();
    vi.restoreAllMocks();
  });

  function providers() {
    return [
      provideRouter([]),
      { provide: CrmService, useValue: crm },
      {
        provide: BulkService,
        useValue: { postImports: vi.fn(() => of({ batchId: 'batch-1', status: 'Completed' })) },
      },
      { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: 'deal-1' })) } },
    ];
  }

  it('deals page lists, filters, pages, creates deal and formats errors', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmDealsComponent],
      providers: providers(),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmDealsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.init();
    fixture.detectChanges();
    expect(component.deals().length).toBe(1);
    expect(component.totalCount()).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('DEAL-1');
    component.search = 'Living';
    component.stage = 'Open';
    component.customerFilter = 'cust-1';
    component.applyFilters();
    await fixture.whenStable();
    component.changePage(2);
    await fixture.whenStable();
    component.showNew.set(true);
    component.customerId = 'cust-1';
    component.ownerSalespersonId = 'sp-1';
    component.expectedAmount = 80000;
    component.title = 'New';
    await component.createDeal();
    expect(crm.postDeal).toHaveBeenCalled();
    crm.postDeal.mockReturnValueOnce(throwError(() => ({ error: { message: 'Bad deal' } })));
    await component.createDeal();
    expect(component.error()).toBe('Bad deal');
  });

  it('deal detail loads versions, edits draft quotation, runs lifecycle actions, downloads PDF and audits', async () => {
    (URL as any).createObjectURL = vi.fn(() => 'blob:x');
    (URL as any).revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    await TestBed.configureTestingModule({
      imports: [CrmDealDetailComponent],
      providers: providers(),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmDealDetailComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.reload();
    expect(component.deal().dealNumber).toBe('DEAL-1');
    await component.selectQuotation('q-1');
    expect(component.quotation().id).toBe('q-1');
    await component.createQuotation();
    await component.createVersion('q-1');
    component.productId = 'prod-1';
    component.quantity = 2;
    await component.addLine();
    await component.removeLine('l-1');
    await component.updateLine('l-1', 2);
    await component.refreshPrices(false);
    expect(component.preview().differences.length).toBe(1);
    await component.refreshPrices(true);
    expect(component.preview()).toBeNull();
    await component.submitApproval();
    component.approvalComment = 'Approved';
    await component.approve();
    await component.rejectApproval();
    await component.send();
    component.evidenceType = 'SignedCopy';
    component.evidenceReference = 'E-1';
    component.channel = 'SignedCopy';
    await component.accept();
    component.note = 'Declined';
    await component.reject();
    await component.withdraw();
    await component.discard();
    component.lostReasonCode = 'Other';
    component.lostReasonText = 'Customer bought locally';
    await component.markLost();
    component.reassignOwnerId = 'sp-1';
    component.reassignReason = 'Territory';
    await component.reassign();
    await component.downloadPdf();
    await component.loadDealAudit();
    await component.loadQuotationAudit();
    expect(component.audit().length).toBe(1);
    expect(String(component.formatLakh(120000))).toContain('1,20,000');
    expect(String(component.formatDate('2026-12-01T10:00:00Z'))).toContain('16:00');
  });

  it('approvals queue lists, expands lines, approves and rejects', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmApprovalsComponent],
      providers: providers(),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmApprovalsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    expect(component.pending().length).toBe(1);
    await component.loadLines('q-1');
    expect(component.lines().length).toBe(1);
    await component.loadLines('q-1');
    component.comment = 'Looks good';
    await component.approve(component.pending()[0]);
    await component.reject(component.pending()[0]);
    expect(crm.approve).toHaveBeenCalled();
    expect(crm.rejectApproval).toHaveBeenCalled();
  });

  it('dashboard loads metrics, lost breakdown and drill-down', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmDashboardComponent],
      providers: providers(),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmDashboardComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    expect(component.dashboard().dealsWonCount).toBe(7);
    expect(component.lostEntries()[0].key).toBe('PriceTooHigh');
    await component.drill('deals-won');
    expect(component.drillItems().length).toBe(1);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('4,20,000');
  });

  it('reference page lists and creates masters, settings and guarded demo data', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmReferenceComponent],
      providers: providers(),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmReferenceComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    expect(component.customers().length).toBe(1);
    component.customerCode = 'C2';
    component.customerName = 'New';
    await component.addCustomer();
    component.productCode = 'P2';
    component.productName = 'Chair';
    await component.addProduct();
    component.priceListCode = 'PL2';
    component.priceListName = 'List 2';
    await component.addPriceList();
    component.itemPriceListId = 'pl-1';
    component.itemProductId = 'prod-1';
    component.itemVersion = 1;
    component.itemUnitPrice = 65000;
    await component.addPriceListItem();
    component.salespersonCode = 'SP2';
    component.salespersonName = 'Karim';
    component.salespersonUserId = 'u2';
    await component.addSalesperson();
    component.threshold = 100000;
    component.validityDays = 15;
    component.expiringSoonDays = 3;
    component.idempotencyDays = 30;
    component.pdfTermsText = 'Terms';
    await component.saveSettings();
    await component.seedDemo();
    component.editCustomer({
      id: 'cust-1',
      code: 'C1',
      name: 'Mr Hasan',
      email: '',
      phone: '',
      city: 'Dhaka',
    });
    await component.addCustomer();
    await component.deleteCustomer('cust-1');
    component.editProduct({ id: 'prod-1', code: 'Sofa', name: 'Sofa' });
    await component.addProduct();
    await component.deleteProduct('prod-1');
    component.editPriceList({ id: 'pl-1', code: 'ACME', name: 'Acme' });
    await component.addPriceList();
    await component.deletePriceList('pl-1');
    await component.deletePriceListItem('item-1');
    component.editSalesperson({ id: 'sp-1', code: 'Rahim', displayName: 'Rahim', userId: 'u1' });
    await component.addSalesperson();
    await component.deleteSalesperson('sp-1');
    component.onImportFileSelected({
      target: { files: [new File(['code,name'], 'crm.csv', { type: 'text/csv' })] },
    } as any);
    component.importIdempotencyKey = 'import-key';
    await component.runImport();
    expect(component.importResult).toContain('batch-1');
    expect(crm.postAdminCustomer).toHaveBeenCalled();
    expect(crm.putAdminCustomer).toHaveBeenCalled();
    expect(crm.putAdminProduct).toHaveBeenCalled();
    expect(crm.putAdminPriceList).toHaveBeenCalled();
    expect(crm.putAdminSalesperson).toHaveBeenCalled();
    expect(crm.deleteAdminCustomer).toHaveBeenCalled();
    expect(crm.putSettings).toHaveBeenCalled();
    expect(crm.postDemoData).toHaveBeenCalled();
    expect(component.formatLakh(100000)).toContain('1,00,000');
    expect(component.formatDate('2026-12-01T10:00:00Z')).toContain('16:00');
  });
});
