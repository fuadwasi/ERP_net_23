import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { ApiService } from '../api.service';
import { ModulesService } from '../proxy/api/modules.service';
import { BulkService } from '../proxy/api/bulk.service';
import { CrmService } from '../proxy/api/crm.service';
import { crmGuard } from '../crm.guard';
import {
  errorMessage,
  formatDhaka,
  formatLakh,
  initials,
  LOST_REASON_KEYS,
  percent,
  statusKey,
  statusTone,
} from './crm-format';
import { CrmDealsComponent } from './crm-deals.component';
import { CrmQuotationsComponent } from './crm-quotations.component';
import { CrmDealDetailComponent } from './crm-deal-detail.component';
import { CrmQuotationComponent } from './crm-quotation.component';
import { CrmAuditComponent } from './crm-audit.component';
import { CrmApprovalsComponent } from './crm-approvals.component';
import { CrmDashboardComponent } from './crm-dashboard.component';
import { CrmReferenceHomeComponent } from './crm-reference-home.component';
import { CrmCustomersComponent } from './crm-customers.component';
import { CrmProductsComponent } from './crm-products.component';
import { CrmPriceListsComponent } from './crm-price-lists.component';
import { CrmSalespeopleComponent } from './crm-salespeople.component';
import { CrmReferenceSettingsComponent } from './crm-reference-settings.component';
import { CrmImportComponent } from './crm-import.component';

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

const sampleQuotation = {
  id: 'q-1',
  dealId: 'deal-1',
  dealNumber: 'DEAL-1',
  customerName: 'Mr Hasan',
  versionNumber: 1,
  status: 'Draft',
  approvalStatus: 'NotRequired',
  lastApprovalInvalidated: false,
  totalAmount: 60000,
  currency: 'BDT',
  contentHash: 'H1',
  validUntilUtc: null,
  createdAtUtc: '2026-12-18T10:00:00Z',
  updatedAtUtc: '2026-12-18T10:00:00Z',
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
};

function crmMock() {
  const call = vi.fn(() => of({}));
  const data = {
    customers: [
      {
        id: 'cust-1',
        code: 'C1',
        name: 'Mr Hasan',
        city: 'Dhaka',
        isActive: true,
        email: 'c@x.test',
        phone: '+8801',
        address: 'Road 1',
        updatedAtUtc: '2026-12-18T10:00:00Z',
      },
    ],
    products: [{ id: 'prod-1', code: 'Sofa', name: 'Sofa 3-Seater', isActive: true }],
    priceLists: [{ id: 'pl-1', code: 'ACME', name: 'Acme 2026', currency: 'BDT', isActive: true }],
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
    salespeople: [
      { id: 'sp-1', code: 'Rahim', displayName: 'Rahim', isActive: true, userId: 'u1' },
    ],
    quotation: sampleQuotation,
    dashboard: {
      month: '2026-12',
      dealsWonCount: 7,
      totalWonValue: 420000,
      acceptedCount: 7,
      sentCount: 18,
      acceptedOfSent: '7 of 18',
      outstandingPipeline: 50000,
      needsReassignment: 1,
      lostByReason: { PriceTooHigh: 2, NoResponse: 1 },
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
        pdfTermsText: 'Terms',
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
    getDealQuotations: vi.fn(() => of([{ ...sampleQuotation, lastApprovalInvalidated: false }])),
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
    createQuotation: vi.fn(() => of(sampleQuotation)),
    getQuotations: vi.fn(() =>
      of({
        items: [{ ...sampleQuotation, dealId: 'deal-1', dealNumber: 'DEAL-1' }],
        totalCount: 1,
      }),
    ),
    getExpiringQuotations: vi.fn(() => of([])),
    getQuotation: vi.fn(() => of(sampleQuotation)),
    addLine: vi.fn(() => of(sampleQuotation)),
    updateLine: vi.fn(() => of(sampleQuotation)),
    deleteLine: vi.fn(() => of(sampleQuotation)),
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
        quotation: sampleQuotation,
      }),
    ),
    submitApproval: vi.fn(() => of({ ...sampleQuotation, approvalStatus: 'Pending' })),
    approve: vi.fn(() => of({ ...sampleQuotation, approvalStatus: 'Approved' })),
    rejectApproval: vi.fn(() => of({ ...sampleQuotation, approvalStatus: 'Rejected' })),
    send: vi.fn(() => of({ ...sampleQuotation, status: 'Sent' })),
    accept: vi.fn(() => of({ ...sampleQuotation, status: 'Accepted' })),
    reject: vi.fn(() => of({ ...sampleQuotation, status: 'Rejected' })),
    withdraw: vi.fn(() => of({ ...sampleQuotation, status: 'Withdrawn' })),
    discard: vi.fn(() => of({ ...sampleQuotation, status: 'Cancelled' })),
    createVersion: vi.fn(() => of({ ...sampleQuotation, id: 'q-2', versionNumber: 2 })),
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
      of([{ ...sampleQuotation, dealNumber: 'DEAL-1', customerName: 'Mr Hasan' }]),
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

function providers(
  crm: ReturnType<typeof crmMock>,
  params: Record<string, string> = { id: 'deal-1' },
) {
  return [
    provideRouter([]),
    { provide: CrmService, useValue: crm },
    {
      provide: BulkService,
      useValue: { postImports: vi.fn(() => of({ batchId: 'batch-1', status: 'Completed' })) },
    },
    { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap(params)) } },
  ];
}

describe('CRM formatting and status helpers', () => {
  it('formats BDT with lakh grouping in English and Bangla', () => {
    expect(formatLakh(420000)).toBe('BDT 4,20,000');
    expect(formatLakh(100000.5)).toBe('BDT 1,00,000.50');
    expect(formatLakh(120000, 'bn-BD')).toContain('\u09F3');
    expect(formatLakh(120000, 'bn-BD')).toContain('\u09E7');
    expect(formatLakh('not-a-number')).toBe('BDT 0');
    expect(formatLakh(-500)).toBe('-BDT 500');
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

  it('maps CRM statuses, initials, percentages and reason keys', () => {
    expect(statusKey('Won')).toBe('crm.statusWon');
    expect(statusKey('Approved')).toBe('crm.approvalApproved');
    expect(statusKey('unknown')).toBe('');
    expect(statusTone('Accepted')).toBe('success');
    expect(statusTone('Draft')).toBe('warning');
    expect(statusTone('Lost')).toBe('danger');
    expect(statusTone('Sent')).toBe('info');
    expect(statusTone('Other')).toBe('neutral');
    expect(initials('Mr Hasan')).toBe('MH');
    expect(initials('Sofa')).toBe('SO');
    expect(initials('')).toBe('?');
    expect(percent(7, 18)).toBe(38.9);
    expect(percent(1, 0)).toBe(0);
    expect(LOST_REASON_KEYS['PriceTooHigh']).toBe('crm.lostReasonPriceTooHigh');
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

describe('CRM workspace components', () => {
  let crm: ReturnType<typeof crmMock>;
  beforeEach(() => {
    crm = crmMock();
    vi.restoreAllMocks();
  });

  it('deals page lists, filters, pages, creates deal and formats errors', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmDealsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmDealsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.init();
    fixture.detectChanges();
    expect(component.deals().length).toBe(1);
    expect(component.totalCount()).toBe(1);
    expect(component.totalPages()).toBe(1);
    component.customers.set([
      ...crm.data.customers,
      { id: 'cust-2', code: 'C2', name: 'Inactive', isActive: false },
    ]);
    component.salespeople.set([
      ...crm.data.salespeople,
      { id: 'sp-2', code: 'Old', displayName: 'Inactive', isActive: false },
    ]);
    expect(component.activeCustomers().map((c) => c.id)).toEqual(['cust-1']);
    expect(component.activeSalespeople().map((s) => s.id)).toEqual(['sp-1']);
    expect(component.initials('Mr Hasan')).toBe('MH');
    expect(component.statusLabel('Open')).toBe('Open');
    expect(component.badgeTone('Open')).toBe('warning');
    expect(fixture.nativeElement.textContent).toContain('DEAL-1');
    component.search = 'Living';
    component.stage = 'Open';
    component.customerFilter = 'cust-1';
    component.applyFilters();
    await fixture.whenStable();
    component.changePage(2);
    await fixture.whenStable();
    component.setStage('Won');
    await fixture.whenStable();
    component.resetFilters();
    await fixture.whenStable();
    component.showNew.set(true);
    component.customerId = 'cust-1';
    component.ownerSalespersonId = 'sp-1';
    component.expectedAmount = 80000;
    component.title = 'New';
    component.expectedCloseDate = '2026-12-31';
    component.notes = 'Note';
    await component.createDeal();
    expect(crm.postDeal).toHaveBeenCalled();
    crm.postDeal.mockReturnValueOnce(throwError(() => ({ error: { message: 'Bad deal' } })));
    await component.createDeal();
    expect(component.error()).toBe('Bad deal');
  });

  it('quotations page lists, filters, sorts, pages and formats', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmQuotationsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmQuotationsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.quotations().length).toBe(1);
    expect(component.totalCount()).toBe(1);
    expect(component.totalPages()).toBe(1);
    expect(component.versionCount()).toBe('1');
    expect(component.statusFilterLabel()).toBe('All statuses');
    expect(component.statusLabel('Draft')).toBe('Draft');
    expect(component.badgeTone('Sent')).toBe('info');
    expect(component.initials('Mr Hasan')).toBe('MH');
    expect(fixture.nativeElement.textContent).toContain('DEAL-1');
    component.search = 'sofa';
    component.setStatus('Draft');
    expect(crm.getQuotations).toHaveBeenCalled();
    component.sort = 'totalAmount:desc';
    component.applySort();
    component.changePage(2);
    await fixture.whenStable();
    component.resetFilters();
    await fixture.whenStable();
    crm.getQuotations.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'List failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('List failed');
  });

  it('deal overview loads deal, version list, lifecycle actions and navigates to quotations', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmDealDetailComponent],
      providers: providers(crm),
    }).compileComponents();
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(CrmDealDetailComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.reload();
    fixture.detectChanges();
    expect(component.deal().dealNumber).toBe('DEAL-1');
    expect(component.versions().length).toBe(1);
    expect(component.salespeople().length).toBe(1);
    component.salespeople.set([
      ...crm.data.salespeople,
      { id: 'sp-2', code: 'Old', displayName: 'Inactive', isActive: false },
    ]);
    expect(component.salespeople().length).toBe(2);
    expect(component.activeSalespeople().map((s) => s.id)).toEqual(['sp-1']);
    expect(component.statusLabel('Open')).toBe('Open');
    expect(component.badgeTone('Won')).toBe('success');
    expect(component.lostReasonLabel('PriceTooHigh')).toBe('Price too high');
    expect(component.versionRoute('q-1')).toEqual(['/crm/deals', 'deal-1', 'quotations', 'q-1']);
    await component.createQuotation();
    expect(crm.createQuotation).toHaveBeenCalled();
    await component.createVersion('q-1');
    expect(crm.createVersion).toHaveBeenCalled();
    component.lostReasonCode = 'Other';
    component.lostReasonText = 'Customer bought locally';
    await component.markLost();
    component.reassignOwnerId = 'sp-1';
    component.reassignReason = 'Territory';
    await component.reassign();
    expect(crm.markDealLost).toHaveBeenCalled();
    expect(crm.reassignDeal).toHaveBeenCalled();
    expect(String(component.formatLakh(120000))).toContain('1,20,000');
    expect(String(component.formatDate('2026-12-01T10:00:00Z'))).toContain('16:00');
    crm.getDeal.mockReturnValueOnce(throwError(() => ({ error: { message: 'Deal failed' } })));
    await component.reload();
    expect(component.error()).toBe('Deal failed');
  });

  it('quotation workspace edits lines, previews prices, runs workflow and downloads PDF', async () => {
    (URL as any).createObjectURL = vi.fn(() => 'blob:x');
    (URL as any).revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    await TestBed.configureTestingModule({
      imports: [CrmQuotationComponent],
      providers: providers(crm, { id: 'deal-1', quotationId: 'q-1' }),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmQuotationComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.reload();
    fixture.detectChanges();
    expect(component.quotation().versionNumber).toBe(1);
    expect(component.deal().dealNumber).toBe('DEAL-1');
    expect(component.products().length).toBe(1);
    expect(component.statusLabel('Sent')).toBe('Sent');
    expect(component.badgeTone('Draft')).toBe('warning');
    expect(component.channelLabel('SignedCopy')).toBe('Signed copy');
    component.productId = 'prod-1';
    component.quantity = 2;
    await component.addLine();
    await component.updateLine('l-1', 2);
    await component.removeLine('l-1');
    await component.refreshPrices(false);
    expect(component.preview().differences.length).toBe(1);
    await component.refreshPrices(true);
    expect(component.preview()).toBeNull();
    component.approvalComment = 'Looks good';
    await component.submitApproval();
    await component.approve();
    await component.rejectApproval();
    await component.send();
    component.evidenceType = 'SignedCopy';
    component.evidenceReference = 'E-1';
    component.channel = 'SignedCopy';
    component.note = 'Declined';
    await component.accept();
    await component.reject();
    await component.withdraw();
    await component.discard();
    await component.downloadPdf();
    expect(crm.addLine).toHaveBeenCalled();
    expect(crm.updateLine).toHaveBeenCalled();
    expect(crm.deleteLine).toHaveBeenCalled();
    expect(crm.refreshPrices).toHaveBeenCalled();
    expect(crm.submitApproval).toHaveBeenCalled();
    expect(crm.approve).toHaveBeenCalled();
    expect(crm.rejectApproval).toHaveBeenCalled();
    expect(crm.send).toHaveBeenCalled();
    expect(crm.accept).toHaveBeenCalled();
    expect(crm.reject).toHaveBeenCalled();
    expect(crm.withdraw).toHaveBeenCalled();
    expect(crm.discard).toHaveBeenCalled();
    expect(URL.createObjectURL).toHaveBeenCalled();
    crm.getQuotation.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Quote failed' } })),
    );
    await component.reload();
    expect(component.error()).toBe('Quote failed');
  });

  it('audit timeline loads deal and quotation audit events', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmAuditComponent],
      providers: providers(crm),
    }).compileComponents();
    const dealFixture = TestBed.createComponent(CrmAuditComponent);
    const dealComponent = dealFixture.componentInstance;
    dealFixture.detectChanges();
    await dealComponent.load();
    expect(dealComponent.items().length).toBe(1);
    expect(dealComponent.actorInitials('u12345678')).toBeTruthy();
    expect(dealComponent.formatDate('2026-12-01T10:00:00Z')).toContain('16:00');
    dealFixture.detectChanges();
    expect(dealFixture.nativeElement.textContent).toContain('crm.deal.create');

    TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [CrmAuditComponent],
      providers: providers(crm, { id: 'deal-1', quotationId: 'q-1' }),
    }).compileComponents();
    const quoteFixture = TestBed.createComponent(CrmAuditComponent);
    const quoteComponent = quoteFixture.componentInstance;
    quoteFixture.detectChanges();
    await quoteComponent.load();
    expect(crm.getQuotationAudit).toHaveBeenCalledWith('q-1');
    expect(quoteComponent.items().length).toBe(1);
    crm.getDealAudit.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Audit failed' } })),
    );
    await quoteComponent.load();
  });

  it('approvals queue lists totals, expands lines, approves, rejects and handles errors', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmApprovalsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmApprovalsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.pending().length).toBe(1);
    expect(component.pendingTotal()).toBe(60000);
    expect(component.initials('Mr Hasan')).toBe('MH');
    expect(component.statusLabel('Pending')).toBe('Pending');
    expect(component.badgeTone('Pending')).toBe('warning');
    await component.loadLines('q-1');
    expect(component.lines().length).toBe(1);
    expect(component.expanded()).toBe('q-1');
    await component.loadLines('q-1');
    expect(component.expanded()).toBeNull();
    component.comment = 'Looks good';
    await component.approve(component.pending()[0]);
    await component.reject(component.pending()[0]);
    expect(crm.approve).toHaveBeenCalled();
    expect(crm.rejectApproval).toHaveBeenCalled();
    crm.getPendingApprovals.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Queue failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Queue failed');
  });

  it('dashboard loads metrics, lost breakdown, bars and drill-down', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmDashboardComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmDashboardComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.dashboard().dealsWonCount).toBe(7);
    expect(component.lostEntries()[0].key).toBe('PriceTooHigh');
    expect(component.lostReasonLabel('PriceTooHigh')).toBe('Price too high');
    expect(component.acceptedPercent()).toBe(38.9);
    expect(component.lostBarWidth(2)).toBe(100);
    expect(component.lostBarWidth(1)).toBe(50);
    expect(component.drillMetricLabel()).toBe('');
    await component.drill('deals-won');
    expect(component.drillItems().length).toBe(1);
    expect(component.drillMetricLabel()).toBe('Deals Won');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('4,20,000');
    crm.getDirectorDashboard.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Dashboard failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Dashboard failed');
  });

  it('reference home loads module counts', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmReferenceHomeComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmReferenceHomeComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.counts()['customers']).toBe(1);
    expect(component.counts()['products']).toBe(1);
    expect(component.counts()['priceLists']).toBe(1);
    expect(component.counts()['salespeople']).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('Reference & Settings');
  });

  it('customers page opens modal CRUD popup, changes status, edits and deletes', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmCustomersComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmCustomersComponent);
    const component = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.customers().length).toBe(1);
    expect(component.activeCount()).toBe(1);
    expect(component.initials('Mr Hasan')).toBe('MH');
    expect(String(component.formatDate('2026-12-01T10:00:00Z'))).toContain('16:00');
    expect(component.formOpen()).toBe(false);
    expect(host.querySelector('[role="dialog"]')).toBeNull();

    const addButton = Array.from(host.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === 'Add Customer',
    );
    expect(addButton).toBeTruthy();
    addButton!.click();
    fixture.detectChanges();
    expect(component.formOpen()).toBe(true);
    expect(component.customerActive).toBe(true);
    const createDialog = host.querySelector('[role="dialog"]') as HTMLElement;
    expect(createDialog).toBeTruthy();
    expect(createDialog.textContent).toContain('Add Customer');
    expect(createDialog.getAttribute('aria-modal')).toBe('true');

    component.search = 'hasan';
    component.applySearch();
    component.customerCode = 'C2';
    component.customerName = 'New';
    component.customerContactName = 'New Contact';
    component.customerEmail = 'n@x.test';
    component.customerPhone = '+8802';
    component.customerCity = 'Dhaka';
    component.customerAddress = 'Road 2';
    component.customerActive = false;
    await component.addCustomer();
    fixture.detectChanges();
    expect(crm.postAdminCustomer).toHaveBeenCalledWith(
      expect.objectContaining({
        code: 'C2',
        name: 'New',
        contactName: 'New Contact',
        isActive: false,
      }),
    );
    expect(component.formOpen()).toBe(false);
    expect(host.querySelector('[role="dialog"]')).toBeNull();

    const existing = crm.data.customers[0];
    component.editCustomer({ ...existing, contactName: 'Hasan Contact' });
    fixture.detectChanges();
    expect(component.editingCustomerId).toBe('cust-1');
    expect(component.formOpen()).toBe(true);
    expect(component.customerActive).toBe(true);
    expect(component.customerContactName).toBe('Hasan Contact');
    expect((host.querySelector('[role="dialog"]') as HTMLElement).textContent).toContain(
      'Edit customer',
    );
    component.customerActive = false;
    await component.addCustomer();
    expect(crm.putAdminCustomer).toHaveBeenCalledWith(
      'cust-1',
      expect.objectContaining({ isActive: false, contactName: 'Hasan Contact' }),
    );
    expect(component.formOpen()).toBe(false);

    component.editCustomer(existing);
    component.cancelEdit();
    expect(component.editingCustomerId).toBe('');
    expect(component.customerCode).toBe('');
    expect(component.customerActive).toBe(true);
    expect(component.formOpen()).toBe(false);

    component.editCustomer(existing);
    component.onEscape();
    expect(component.formOpen()).toBe(false);

    crm.putAdminCustomer.mockClear();
    expect(component.statusActionLabel(existing)).toBe('Deactivate');
    await component.toggleCustomerStatus(existing);
    expect(crm.putAdminCustomer).toHaveBeenCalledWith(
      'cust-1',
      expect.objectContaining({
        code: 'C1',
        name: 'Mr Hasan',
        isActive: false,
      }),
    );
    expect(component.statusActionLabel({ ...existing, isActive: false })).toBe('Activate');

    crm.postAdminCustomer.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Customer save failed' } })),
    );
    component.openCreateCustomer();
    component.customerCode = 'ERR';
    component.customerName = 'Error Customer';
    await component.addCustomer();
    expect(component.error()).toBe('Customer save failed');
    expect(component.formOpen()).toBe(true);
    component.closeCustomerModal();
    expect(component.formOpen()).toBe(false);

    await component.deleteCustomer('cust-1');
    expect(crm.deleteAdminCustomer).toHaveBeenCalled();
    crm.getCustomers.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Customer failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Customer failed');
  });

  it('products page searches, creates, edits, cancels and deletes', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmProductsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmProductsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.products().length).toBe(1);
    expect(component.activeCount()).toBe(1);
    component.search = 'sofa';
    component.applySearch();
    component.productCode = 'P2';
    component.productName = 'Chair';
    await component.addProduct();
    expect(crm.postAdminProduct).toHaveBeenCalled();
    component.editProduct(crm.data.products[0]);
    expect(component.editingProductId).toBe('prod-1');
    await component.addProduct();
    expect(crm.putAdminProduct).toHaveBeenCalled();
    component.cancelEdit();
    await component.deleteProduct('prod-1');
    expect(crm.deleteAdminProduct).toHaveBeenCalled();
    crm.getProducts.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Product failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Product failed');
  });

  it('price lists page switches tabs, manages lists and price entries', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmPriceListsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmPriceListsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.priceLists().length).toBe(1);
    expect(component.items().length).toBe(1);
    expect(component.products().length).toBe(1);
    expect(component.formatLakh(100000)).toContain('1,00,000');
    expect(component.activeTab()).toBe('lists');
    component.switchTab('items');
    expect(component.activeTab()).toBe('items');
    fixture.detectChanges();
    component.priceListCode = 'PL2';
    component.priceListName = 'List 2';
    await component.addPriceList();
    expect(crm.postAdminPriceList).toHaveBeenCalled();
    component.editPriceList(crm.data.priceLists[0]);
    await component.addPriceList();
    expect(crm.putAdminPriceList).toHaveBeenCalled();
    component.cancelPriceListEdit();
    await component.deletePriceList('pl-1');
    expect(crm.deleteAdminPriceList).toHaveBeenCalled();
    component.itemPriceListId = 'pl-1';
    component.itemProductId = 'prod-1';
    component.itemVersion = 1;
    component.itemUnitPrice = 65000;
    await component.addPriceListItem();
    expect(crm.postAdminPriceListItem).toHaveBeenCalled();
    await component.deletePriceListItem('item-1');
    expect(crm.deleteAdminPriceListItem).toHaveBeenCalled();
    crm.getPriceLists.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Price failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Price failed');
  });

  it('salespeople page searches, creates, edits, cancels and deletes', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmSalespeopleComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmSalespeopleComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    fixture.detectChanges();
    expect(component.salespeople().length).toBe(1);
    expect(component.activeCount()).toBe(1);
    expect(component.initials('Rahim Uddin')).toBe('RU');
    component.search = 'rahim';
    component.applySearch();
    component.salespersonCode = 'SP2';
    component.salespersonName = 'Karim';
    component.salespersonUserId = 'u2';
    await component.addSalesperson();
    expect(crm.postAdminSalesperson).toHaveBeenCalled();
    component.editSalesperson(crm.data.salespeople[0]);
    await component.addSalesperson();
    expect(crm.putAdminSalesperson).toHaveBeenCalled();
    component.cancelEdit();
    await component.deleteSalesperson('sp-1');
    expect(crm.deleteAdminSalesperson).toHaveBeenCalled();
    crm.getSalespeople.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Sales failed' } })),
    );
    await component.load();
    expect(component.error()).toBe('Sales failed');
  });

  it('reference settings load and save policy values', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmReferenceSettingsComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmReferenceSettingsComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.load();
    expect(component.threshold).toBe(100000);
    expect(component.pdfTermsText).toBe('Terms');
    component.threshold = 120000;
    component.validityDays = 20;
    component.expiringSoonDays = 5;
    component.idempotencyDays = 45;
    component.pdfTermsText = 'Updated terms';
    component.allowSelfApproval = true;
    await component.saveSettings();
    expect(crm.putSettings).toHaveBeenCalled();
    crm.getSettings.mockReturnValueOnce(
      throwError(() => ({ error: { message: 'Settings failed' } })),
    );
    await component.saveSettings();
  });

  it('import page handles files, import results and guarded demo seeding', async () => {
    await TestBed.configureTestingModule({
      imports: [CrmImportComponent],
      providers: providers(crm),
    }).compileComponents();
    const fixture = TestBed.createComponent(CrmImportComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    await component.runImport();
    expect(component.error()).toBe('File');
    component.importIdempotencyKey = 'import-key';
    component.importType = 'crm-products';
    component.importDryRun = false;
    component.onImportFileSelected({
      target: { files: [new File(['code,name'], 'crm.csv', { type: 'text/csv' })] },
    } as any);
    await component.runImport();
    expect(component.importResult).toContain('batch-1');
    component.demoProfile = 'AcmeScenario';
    await component.seedDemo();
    expect(crm.postDemoData).toHaveBeenCalled();
    crm.postDemoData.mockReturnValueOnce(throwError(() => ({ error: { message: 'Seed failed' } })));
    await component.seedDemo();
    expect(component.error()).toBe('Seed failed');
  });
});
