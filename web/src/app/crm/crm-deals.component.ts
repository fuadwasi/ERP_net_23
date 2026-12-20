import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { PagerComponent } from '../pager.component';
import { CrmService } from '../proxy/api/crm.service';
import {
  errorMessage,
  formatDhaka,
  formatLakh,
  initials,
  statusKey,
  statusTone,
} from './crm-format';

@Component({
  selector: 'app-crm-deals',
  imports: [FormsModule, RouterLink, PagerComponent],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow">{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.deals') }}</span>
          <h1>{{ i18n.t('crm.deals') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.dealsSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
          <button type="button" (click)="showNew.set(!showNew())">
            {{ i18n.t('crm.newDeal') }}
          </button>
        </div>
      </header>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }

      <section class="crm-metric-grid" aria-label="Deal overview metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.totalDeals') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">#</span>
          </div>
          <div class="crm-metric-value">{{ totalCount() }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.allStages') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.currentPage') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">P</span>
          </div>
          <div class="crm-metric-value">{{ page() }} / {{ totalPages() }}</div>
          <p class="crm-metric-hint">{{ deals().length }} / {{ totalCount() }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.customersAvailable') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">C</span>
          </div>
          <div class="crm-metric-value">{{ customers().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.customerList') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.salespeopleAvailable') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">S</span>
          </div>
          <div class="crm-metric-value">{{ salespeople().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.salespersonList') }}</p>
        </article>
      </section>

      @if (showNew()) {
        <section class="crm-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.newDeal') }}</h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.newDealSubtitle') }}</p>
            </div>
            <button type="button" class="secondary" (click)="resetNewDeal()">
              {{ i18n.t('crm.cancel') }}
            </button>
          </div>
          <form (ngSubmit)="createDeal()" class="crm-form-panel">
            <p class="crm-form-section">{{ i18n.t('crm.dealBasics') }}</p>
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.customer') }}
                <select name="customerId" [(ngModel)]="customerId" required>
                  <option value="">{{ i18n.t('common.select') }}</option>
                  @for (c of activeCustomers(); track c.id) {
                    <option [value]="c.id">{{ c.name }}</option>
                  }
                </select>
              </label>
              <label
                >{{ i18n.t('crm.owner') }}
                <select name="ownerSalespersonId" [(ngModel)]="ownerSalespersonId">
                  <option value="">{{ i18n.t('common.select') }}</option>
                  @for (s of activeSalespeople(); track s.id) {
                    <option [value]="s.id">{{ s.displayName }}</option>
                  }
                </select>
              </label>
              <label
                >{{ i18n.t('crm.titleField') }}<input name="title" [(ngModel)]="title"
              /></label>
            </div>
            <p class="crm-form-section">{{ i18n.t('crm.commercialDetails') }}</p>
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.expectedAmount') }}
                <input
                  name="expectedAmount"
                  type="number"
                  min="0"
                  step="0.01"
                  [(ngModel)]="expectedAmount"
                  required
              /></label>
              <label
                >{{ i18n.t('crm.expectedCloseDate')
                }}<input name="expectedCloseDate" type="date" [(ngModel)]="expectedCloseDate"
              /></label>
              <label>{{ i18n.t('crm.notes') }}<input name="notes" [(ngModel)]="notes" /></label>
            </div>
            <div class="crm-form-actions">
              <button type="submit">{{ i18n.t('crm.newDeal') }}</button>
              <button type="button" class="secondary" (click)="resetNewDeal()">
                {{ i18n.t('crm.cancel') }}
              </button>
            </div>
          </form>
        </section>
      }

      <section class="crm-card crm-toolbar">
        <form (ngSubmit)="applyFilters()" class="form-grid">
          <label
            >{{ i18n.t('crm.search') }}
            <input
              name="search"
              [(ngModel)]="search"
              [placeholder]="i18n.t('crm.searchPlaceholder')"
          /></label>
          <label
            >{{ i18n.t('crm.stage') }}
            <select name="stage" [(ngModel)]="stage" (ngModelChange)="applyFilters()">
              <option value="">{{ i18n.t('crm.allStages') }}</option>
              <option value="Open">{{ i18n.t('crm.statusOpen') }}</option>
              <option value="Won">{{ i18n.t('crm.statusWon') }}</option>
              <option value="Lost">{{ i18n.t('crm.statusLost') }}</option>
            </select>
          </label>
          <label
            >{{ i18n.t('crm.customer') }}
            <select
              name="filterCustomer"
              [(ngModel)]="customerFilter"
              (ngModelChange)="applyFilters()"
            >
              <option value="">{{ i18n.t('common.select') }}</option>
              @for (c of customers(); track c.id) {
                <option [value]="c.id">{{ c.name }}</option>
              }
            </select>
          </label>
          <div class="crm-toolbar-actions">
            <button type="submit" class="secondary">{{ i18n.t('common.search') }}</button>
            <button type="button" class="ghost" (click)="resetFilters()">
              {{ i18n.t('crm.resetFilters') }}
            </button>
          </div>
        </form>
        <div class="crm-chip-row">
          <button
            type="button"
            class="crm-chip"
            [class.active]="stage === ''"
            (click)="setStage('')"
          >
            {{ i18n.t('crm.allStages') }}
          </button>
          <button
            type="button"
            class="crm-chip"
            [class.active]="stage === 'Open'"
            (click)="setStage('Open')"
          >
            {{ i18n.t('crm.statusOpen') }}
          </button>
          <button
            type="button"
            class="crm-chip"
            [class.active]="stage === 'Won'"
            (click)="setStage('Won')"
          >
            {{ i18n.t('crm.statusWon') }}
          </button>
          <button
            type="button"
            class="crm-chip"
            [class.active]="stage === 'Lost'"
            (click)="setStage('Lost')"
          >
            {{ i18n.t('crm.statusLost') }}
          </button>
        </div>
      </section>

      <section class="crm-card crm-table-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.deals') }}</h2>
            <p class="crm-card-subtitle">{{ totalCount() }} · {{ i18n.t('crm.totalDeals') }}</p>
          </div>
        </div>
        @if (loading()) {
          <p class="muted">{{ i18n.t('crm.loading') }}</p>
        }
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ i18n.t('crm.dealNumber') }}</th>
                <th>{{ i18n.t('crm.customer') }}</th>
                <th>{{ i18n.t('crm.owner') }}</th>
                <th>{{ i18n.t('crm.expectedAmount') }}</th>
                <th>{{ i18n.t('crm.stage') }}</th>
                <th>{{ i18n.t('crm.total') }}</th>
                <th>{{ i18n.t('crm.updatedAt') }}</th>
                <th>{{ i18n.t('crm.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (d of deals(); track d.id) {
                <tr>
                  <td>
                    <div class="crm-entity">
                      <span class="crm-avatar" aria-hidden="true">{{
                        initials(d.customerName)
                      }}</span>
                      <div class="crm-entity-text">
                        <span class="crm-entity-name">{{ d.dealNumber }}</span>
                        <span class="crm-entity-sub">{{ d.title || '-' }}</span>
                      </div>
                    </div>
                  </td>
                  <td>{{ d.customerName }}</td>
                  <td>
                    <div class="crm-entity">
                      <span class="crm-avatar" aria-hidden="true">{{ initials(d.ownerName) }}</span>
                      <div class="crm-entity-text">
                        <span class="crm-entity-name">{{ d.ownerName }}</span>
                        @if (d.ownerIsActive === false) {
                          <span class="crm-badge crm-badge-danger">
                            {{ i18n.t('crm.inactive') }}
                          </span>
                        }
                      </div>
                    </div>
                  </td>
                  <td class="crm-amount">{{ formatLakh(d.expectedAmount) }}</td>
                  <td>
                    <span class="crm-badge crm-badge-{{ badgeTone(d.stage) }}">
                      {{ statusLabel(d.stage) }}
                    </span>
                  </td>
                  <td class="crm-amount">
                    @if (d.wonQuotationTotalAmount != null) {
                      {{ formatLakh(d.wonQuotationTotalAmount) }}
                    } @else {
                      <span class="crm-amount-muted">-</span>
                    }
                  </td>
                  <td>{{ formatDate(d.updatedAtUtc) }}</td>
                  <td>
                    <div class="crm-table-actions">
                      <a class="crm-link-button" [routerLink]="['/crm/deals', d.id]">
                        {{ i18n.t('crm.viewDeal') }}
                      </a>
                    </div>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8">
                    <div class="crm-empty">
                      <span class="crm-empty-icon" aria-hidden="true">◎</span>
                      <p class="crm-empty-title">{{ i18n.t('crm.noData') }}</p>
                      <p class="crm-empty-hint">{{ i18n.t('crm.newDealSubtitle') }}</p>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pager
          [page]="page()"
          [pageSize]="pageSize()"
          [totalCount]="totalCount()"
          (pageChange)="changePage($event)"
        />
      </section>
    </div>
  `,
})
export class CrmDealsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly deals = signal<any[]>([]);
  readonly customers = signal<any[]>([]);
  readonly salespeople = signal<any[]>([]);
  readonly activeCustomers = computed(() =>
    this.customers().filter((customer) => customer.isActive !== false),
  );
  readonly activeSalespeople = computed(() =>
    this.salespeople().filter((person) => person.isActive !== false),
  );
  readonly page = signal(1);
  readonly pageSize = signal(50);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly showNew = signal(false);
  search = '';
  stage = '';
  customerFilter = '';
  customerId = '';
  ownerSalespersonId = '';
  expectedAmount: number | null = null;
  title = '';
  expectedCloseDate = '';
  notes = '';

  ngOnInit(): void {
    void this.init();
  }

  async init(): Promise<void> {
    try {
      const [customers, salespeople] = await Promise.all([
        firstValueFrom(this.crm.getCustomers()),
        firstValueFrom(this.crm.getSalespeople()),
      ]);
      this.customers.set(Array.isArray(customers) ? customers : []);
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
    } catch {
      /* filters tolerate unavailable reference lists */
    }
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(
        this.crm.getDeals({
          page: this.page(),
          pageSize: this.pageSize(),
          stage: this.stage || undefined,
          customerId: this.customerFilter || undefined,
          search: this.search || undefined,
        }),
      );
      this.deals.set(Array.isArray(result) ? result : (result?.items ?? []));
      this.totalCount.set(Array.isArray(result) ? result.length : Number(result?.totalCount ?? 0));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  applyFilters(): void {
    this.page.set(1);
    void this.load();
  }

  setStage(stage: string): void {
    this.stage = stage;
    this.applyFilters();
  }

  resetFilters(): void {
    this.search = '';
    this.stage = '';
    this.customerFilter = '';
    this.applyFilters();
  }

  changePage(p: number): void {
    this.page.set(p);
    void this.load();
  }

  totalPages(): number {
    if (this.pageSize() <= 0 || this.totalCount() <= 0) return 1;
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize()));
  }

  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }

  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  initials(value: any): string {
    return initials(value);
  }

  statusLabel(value: any): string {
    const key = statusKey(value);
    return key ? this.i18n.t(key) : String(value ?? '');
  }

  badgeTone(value: any): string {
    return statusTone(value);
  }

  resetNewDeal(): void {
    this.showNew.set(false);
    this.customerId = '';
    this.ownerSalespersonId = '';
    this.expectedAmount = null;
    this.title = '';
    this.expectedCloseDate = '';
    this.notes = '';
  }

  async createDeal(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.crm.postDeal({
          customerId: this.customerId,
          ownerSalespersonId: this.ownerSalespersonId || undefined,
          expectedAmount: this.expectedAmount,
          title: this.title || undefined,
          expectedCloseDate: this.expectedCloseDate || undefined,
          notes: this.notes || undefined,
        }),
      );
      this.message.set(this.i18n.t('crm.dealCreated'));
      this.resetNewDeal();
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
