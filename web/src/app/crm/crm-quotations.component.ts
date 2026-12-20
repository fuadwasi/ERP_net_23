import { Component, OnInit, inject, signal } from '@angular/core';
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
  selector: 'app-crm-quotations',
  imports: [FormsModule, RouterLink, PagerComponent],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.quotations') }}</span
          >
          <h1>{{ i18n.t('crm.quotations') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.quotationsSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
        </div>
      </header>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }

      <section class="crm-metric-grid" aria-label="Quotation overview metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.totalQuotations') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">Q</span>
          </div>
          <div class="crm-metric-value">{{ totalCount() }}</div>
          <p class="crm-metric-hint">{{ statusFilterLabel() }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.currentPage') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">P</span>
          </div>
          <div class="crm-metric-value">{{ page() }} / {{ totalPages() }}</div>
          <p class="crm-metric-hint">{{ quotations().length }} / {{ totalCount() }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.version') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">V</span>
          </div>
          <div class="crm-metric-value">{{ versionCount() }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.quotationStatus') }}</p>
        </article>
      </section>

      <section class="crm-card crm-toolbar">
        <form (ngSubmit)="applyFilters()" class="form-grid">
          <label
            >{{ i18n.t('crm.search') }}
            <input
              name="quotationSearch"
              [(ngModel)]="search"
              [placeholder]="i18n.t('crm.searchPlaceholder')"
          /></label>
          <label
            >{{ i18n.t('crm.quotationStatus') }}
            <select
              name="quotationStatus"
              [(ngModel)]="statusFilter"
              (ngModelChange)="applyFilters()"
            >
              <option value="">{{ i18n.t('crm.allStatuses') }}</option>
              <option value="Draft">{{ i18n.t('crm.statusDraft') }}</option>
              <option value="Sent">{{ i18n.t('crm.statusSent') }}</option>
              <option value="Accepted">{{ i18n.t('crm.statusAccepted') }}</option>
              <option value="Rejected">{{ i18n.t('crm.statusRejected') }}</option>
              <option value="Withdrawn">{{ i18n.t('crm.statusWithdrawn') }}</option>
              <option value="Expired">{{ i18n.t('crm.statusExpired') }}</option>
              <option value="Cancelled">{{ i18n.t('crm.statusCancelled') }}</option>
            </select>
          </label>
          <label
            >{{ i18n.t('crm.lastUpdated') }}
            <select name="quotationSort" [(ngModel)]="sort" (ngModelChange)="applySort()">
              <option value="updatedAtUtc:desc">{{ i18n.t('crm.sortNewest') }}</option>
              <option value="updatedAtUtc:asc">{{ i18n.t('crm.sortOldest') }}</option>
              <option value="totalAmount:desc">{{ i18n.t('crm.sortAmountHigh') }}</option>
              <option value="totalAmount:asc">{{ i18n.t('crm.sortAmountLow') }}</option>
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
          @for (chip of statusChips; track chip.value) {
            <button
              type="button"
              class="crm-chip"
              [class.active]="statusFilter === chip.value"
              (click)="setStatus(chip.value)"
            >
              {{ i18n.t(chip.key) }}
            </button>
          }
        </div>
      </section>

      <section class="crm-card crm-table-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.quotations') }}</h2>
            <p class="crm-card-subtitle">
              {{ totalCount() }} · {{ i18n.t('crm.totalQuotations') }}
            </p>
          </div>
        </div>
        @if (loading()) {
          <p class="muted">{{ i18n.t('crm.loading') }}</p>
        }
        <div class="table-wrap">
          <table class="crm-quotations-table">
            <thead>
              <tr>
                <th>{{ i18n.t('crm.dealNumber') }}</th>
                <th>{{ i18n.t('crm.customer') }}</th>
                <th>{{ i18n.t('crm.version') }}</th>
                <th>{{ i18n.t('crm.status') }}</th>
                <th>{{ i18n.t('crm.approvalStatus') }}</th>
                <th>{{ i18n.t('crm.total') }}</th>
                <th>{{ i18n.t('crm.validUntil') }}</th>
                <th>{{ i18n.t('crm.updatedAt') }}</th>
                <th>{{ i18n.t('crm.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (q of quotations(); track q.id) {
                <tr>
                  <td>
                    <span class="crm-badge crm-badge-neutral crm-deal-ref">
                      {{ q.dealNumber || '-' }}
                    </span>
                  </td>
                  <td>
                    <div class="crm-entity">
                      <span class="crm-avatar" aria-hidden="true">{{
                        initials(q.customerName)
                      }}</span>
                      <div class="crm-entity-text">
                        <span class="crm-entity-name">{{ q.customerName || '-' }}</span>
                      </div>
                    </div>
                  </td>
                  <td class="crm-nowrap">{{ i18n.t('crm.versionShort') }}{{ q.versionNumber }}</td>
                  <td class="crm-nowrap">
                    <span class="crm-badge crm-badge-{{ badgeTone(q.status) }}">
                      {{ statusLabel(q.status) }}
                    </span>
                  </td>
                  <td class="crm-nowrap">
                    <span class="crm-badge crm-badge-{{ badgeTone(q.approvalStatus) }}">
                      {{ statusLabel(q.approvalStatus) }}
                    </span>
                  </td>
                  <td class="crm-amount">{{ formatLakh(q.totalAmount) }}</td>
                  <td class="crm-nowrap">{{ formatDate(q.validUntilUtc) }}</td>
                  <td class="crm-nowrap">{{ formatDate(q.updatedAtUtc || q.createdAtUtc) }}</td>
                  <td>
                    <div class="crm-table-actions">
                      <a
                        class="crm-link-button"
                        [routerLink]="['/crm/deals', q.dealId, 'quotations', q.id]"
                      >
                        {{ i18n.t('crm.openWorkspace') }}
                      </a>
                    </div>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="9">
                    <div class="crm-empty">
                      <span class="crm-empty-icon" aria-hidden="true">◎</span>
                      <p class="crm-empty-title">{{ i18n.t('crm.noData') }}</p>
                      <p class="crm-empty-hint">{{ i18n.t('crm.quotationsSubtitle') }}</p>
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
export class CrmQuotationsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly quotations = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(50);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly error = signal('');
  search = '';
  statusFilter = '';
  sort = 'updatedAtUtc:desc';
  readonly statusChips = [
    { value: '', key: 'crm.allStatuses' },
    { value: 'Draft', key: 'crm.statusDraft' },
    { value: 'Sent', key: 'crm.statusSent' },
    { value: 'Accepted', key: 'crm.statusAccepted' },
    { value: 'Rejected', key: 'crm.statusRejected' },
    { value: 'Expired', key: 'crm.statusExpired' },
  ];

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const [sortBy, sortDir] = this.sort.split(':');
      const result: any = await firstValueFrom(
        this.crm.getQuotations({
          page: this.page(),
          pageSize: this.pageSize(),
          status: this.statusFilter || undefined,
          search: this.search || undefined,
          sortBy,
          sortDir,
        }),
      );
      this.quotations.set(Array.isArray(result) ? result : (result?.items ?? []));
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

  applySort(): void {
    this.applyFilters();
  }

  setStatus(value: string): void {
    this.statusFilter = value;
    this.applyFilters();
  }

  resetFilters(): void {
    this.search = '';
    this.statusFilter = '';
    this.sort = 'updatedAtUtc:desc';
    this.applyFilters();
  }

  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }

  totalPages(): number {
    if (this.pageSize() <= 0 || this.totalCount() <= 0) return 1;
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize()));
  }

  statusFilterLabel(): string {
    if (!this.statusFilter) return this.i18n.t('crm.allStatuses');
    const key = statusKey(this.statusFilter);
    return key ? this.i18n.t(key) : this.statusFilter;
  }

  versionCount(): string {
    const versions = this.quotations()
      .map((q) => Number(q.versionNumber ?? 0))
      .filter((n) => Number.isFinite(n));
    return versions.length ? String(Math.max(...versions)) : '0';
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
}
