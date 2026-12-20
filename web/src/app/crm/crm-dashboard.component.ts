import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh, LOST_REASON_KEYS, percent } from './crm-format';

@Component({
  selector: 'app-crm-dashboard',
  imports: [FormsModule],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.dashboard') }}</span
          >
          <h1>{{ i18n.t('crm.dashboard') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.dashboardSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <label
            >{{ i18n.t('crm.month') }}
            <input name="month" type="month" [(ngModel)]="month" />
          </label>
          <button type="button" (click)="load()">{{ i18n.t('crm.applyMonth') }}</button>
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
        </div>
      </header>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }

      @if (dashboard()) {
        <section class="crm-metric-grid" aria-label="Director dashboard metrics">
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.dealsWon') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">W</span>
            </div>
            <div class="crm-metric-value">{{ dashboard().dealsWonCount }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.wonDealsHint') }}</p>
            <div class="actions">
              <button type="button" class="secondary" (click)="drill('deals-won')">
                {{ i18n.t('crm.drill') }}
              </button>
            </div>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.wonValue') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">৳</span>
            </div>
            <div class="crm-metric-value">{{ formatLakh(dashboard().totalWonValue) }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.wonValueHint') }}</p>
            <div class="actions">
              <button type="button" class="secondary" (click)="drill('deals-won')">
                {{ i18n.t('crm.drill') }}
              </button>
            </div>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.acceptedOfSent') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">%</span>
            </div>
            <div class="crm-metric-value">{{ dashboard().acceptedOfSent }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.acceptedOfSentHint') }}</p>
            <div class="actions">
              <button type="button" class="secondary" (click)="drill('accepted')">
                {{ i18n.t('crm.drill') }}
              </button>
            </div>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.outstandingPipeline') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">↗</span>
            </div>
            <div class="crm-metric-value">{{ formatLakh(dashboard().outstandingPipeline) }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.outstandingPipelineHint') }}</p>
            <div class="actions">
              <button type="button" class="secondary" (click)="drill('pipeline')">
                {{ i18n.t('crm.drill') }}
              </button>
            </div>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.needsReassignment') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">!</span>
            </div>
            <div class="crm-metric-value">{{ dashboard().needsReassignment }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.needsReassignmentHint') }}</p>
            <div class="actions">
              <button type="button" class="secondary" (click)="drill('needs-reassignment')">
                {{ i18n.t('crm.drill') }}
              </button>
            </div>
          </article>
        </section>

        <section class="crm-grid-2">
          <article class="crm-card">
            <div class="crm-card-head">
              <div>
                <h2 class="crm-card-title">{{ i18n.t('crm.monthlySummary') }}</h2>
                <p class="crm-card-subtitle">
                  {{ dashboard().month }} · {{ i18n.t('crm.dashboard') }}
                </p>
              </div>
              <span class="crm-badge crm-badge-info">{{ i18n.t('crm.monthlyIntelligence') }}</span>
            </div>
            <div class="crm-stack">
              <div>
                <div class="crm-timeline-head">
                  <span class="crm-bar-label">{{ i18n.t('crm.acceptanceRate') }}</span>
                  <span class="crm-bar-value">
                    {{ dashboard().acceptedCount }} / {{ dashboard().sentCount }} ·
                    {{ acceptedPercent() }}%
                  </span>
                </div>
                <div class="crm-progress" aria-hidden="true">
                  <div class="crm-progress-bar" [style.width.%]="acceptedPercent()"></div>
                </div>
              </div>
              <div class="crm-info-box">
                <strong>{{ i18n.t('crm.commercialDetails') }}</strong>
                {{ i18n.t('crm.wonValue') }}: {{ formatLakh(dashboard().totalWonValue) }} ·
                {{ i18n.t('crm.outstandingPipeline') }}:
                {{ formatLakh(dashboard().outstandingPipeline) }}
              </div>
            </div>
          </article>

          <article class="crm-card">
            <div class="crm-card-head">
              <div>
                <h2 class="crm-card-title">{{ i18n.t('crm.lostReasonBreakdown') }}</h2>
                <p class="crm-card-subtitle">{{ i18n.t('crm.lostReasonHint') }}</p>
              </div>
            </div>
            <div class="crm-bar-list">
              @for (entry of lostEntries(); track entry.key) {
                <div class="crm-bar-row">
                  <div class="crm-bar-meta">
                    <span class="crm-bar-label">{{ lostReasonLabel(entry.key) }}</span>
                    <span class="crm-bar-value">{{ entry.value }}</span>
                  </div>
                  <div class="crm-progress" aria-hidden="true">
                    <div class="crm-progress-bar" [style.width.%]="lostBarWidth(entry.value)"></div>
                  </div>
                </div>
              } @empty {
                <p class="muted">{{ i18n.t('crm.noData') }}</p>
              }
            </div>
          </article>
        </section>
      }

      <section class="crm-card crm-table-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.drillDownTitle') }}</h2>
            <p class="crm-card-subtitle">
              @if (drillItems().length) {
                {{ i18n.t('crm.drillMetric') }}: {{ drillMetricLabel() }}
              } @else {
                {{ i18n.t('crm.drillDownHint') }}
              }
            </p>
          </div>
        </div>
        @if (drillItems().length) {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ i18n.t('crm.titleField') }}</th>
                  <th>{{ i18n.t('crm.total') }}</th>
                  <th>{{ i18n.t('crm.validUntil') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (item of drillItems(); track $index) {
                  <tr>
                    <td>{{ item.dealNumber || item.quotationId || item.dealId }}</td>
                    <td class="crm-amount">
                      {{ formatLakh(item.totalAmount ?? item.expectedAmount) }}
                    </td>
                    <td>
                      {{ formatDate(item.validUntilUtc || item.wonAtUtc || item.acceptedAtUtc) }}
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        } @else {
          <div class="crm-empty">
            <span class="crm-empty-icon" aria-hidden="true">◎</span>
            <p class="crm-empty-title">{{ i18n.t('crm.drillDownTitle') }}</p>
            <p class="crm-empty-hint">{{ i18n.t('crm.drillDownHint') }}</p>
          </div>
        }
      </section>
    </div>
  `,
})
export class CrmDashboardComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly dashboard = signal<any>(null);
  readonly drillItems = signal<any[]>([]);
  readonly drillMetric = signal('');
  readonly loading = signal(false);
  readonly error = signal('');
  month = '2026-12';

  ngOnInit(): void {
    void this.load();
  }

  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }

  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  lostEntries(): Array<{ key: string; value: number }> {
    const map = this.dashboard()?.lostByReason ?? {};
    return Object.keys(map).map((key) => ({ key, value: Number(map[key]) }));
  }

  lostReasonLabel(code: string): string {
    const key = LOST_REASON_KEYS[code];
    return key ? this.i18n.t(key) : code;
  }

  acceptedPercent(): number {
    const data = this.dashboard();
    if (!data) return 0;
    return percent(data.acceptedCount, data.sentCount);
  }

  lostBarWidth(value: number): number {
    const values = this.lostEntries().map((entry) => entry.value);
    const max = values.length ? Math.max(...values) : 0;
    if (max <= 0) return 0;
    return Math.max(4, Math.round((Number(value ?? 0) / max) * 100));
  }

  drillMetricLabel(): string {
    const metric = this.drillMetric();
    switch (metric) {
      case 'deals-won':
        return this.i18n.t('crm.dealsWon');
      case 'accepted':
        return this.i18n.t('crm.acceptedOfSent');
      case 'pipeline':
        return this.i18n.t('crm.outstandingPipeline');
      case 'needs-reassignment':
        return this.i18n.t('crm.needsReassignment');
      default:
        return metric;
    }
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      this.dashboard.set(
        await firstValueFrom(this.crm.getDirectorDashboard(this.month || undefined)),
      );
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  async drill(metric: string): Promise<void> {
    this.error.set('');
    try {
      const result = await firstValueFrom(
        this.crm.getDirectorDrill(metric, this.month || undefined),
      );
      this.drillMetric.set(metric);
      this.drillItems.set(result?.items ?? []);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
