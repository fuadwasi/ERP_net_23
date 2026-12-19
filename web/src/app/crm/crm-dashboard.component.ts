import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-dashboard',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('crm.dashboard') }}</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }
      <section class="card">
        <div class="form-grid">
          <label
            >{{ i18n.t('crm.month') }}<input name="month" type="month" [(ngModel)]="month"
          /></label>
          <div>
            <button type="button" (click)="load()">{{ i18n.t('common.search') }}</button>
          </div>
        </div>
      </section>
      @if (dashboard()) {
        <section class="summary-grid">
          <article class="card">
            <h2>{{ i18n.t('crm.dealsWon') }}</h2>
            <p class="big">{{ dashboard().dealsWonCount }}</p>
            <button type="button" class="secondary" (click)="drill('deals-won')">
              {{ i18n.t('crm.drill') }}
            </button>
          </article>
          <article class="card">
            <h2>{{ i18n.t('crm.wonValue') }}</h2>
            <p class="big">{{ formatLakh(dashboard().totalWonValue) }}</p>
            <button type="button" class="secondary" (click)="drill('deals-won')">
              {{ i18n.t('crm.drill') }}
            </button>
          </article>
          <article class="card">
            <h2>{{ i18n.t('crm.acceptedOfSent') }}</h2>
            <p class="big">{{ dashboard().acceptedOfSent }}</p>
            <button type="button" class="secondary" (click)="drill('accepted')">
              {{ i18n.t('crm.drill') }}
            </button>
          </article>
          <article class="card">
            <h2>{{ i18n.t('crm.outstandingPipeline') }}</h2>
            <p class="big">{{ formatLakh(dashboard().outstandingPipeline) }}</p>
            <button type="button" class="secondary" (click)="drill('pipeline')">
              {{ i18n.t('crm.drill') }}
            </button>
          </article>
          <article class="card">
            <h2>{{ i18n.t('crm.needsReassignment') }}</h2>
            <p class="big">{{ dashboard().needsReassignment }}</p>
            <button type="button" class="secondary" (click)="drill('needs-reassignment')">
              {{ i18n.t('crm.drill') }}
            </button>
          </article>
        </section>
        <section class="card">
          <h2>{{ i18n.t('crm.lostByReason') }}</h2>
          <table>
            <thead>
              <tr>
                <th>{{ i18n.t('crm.reason') }}</th>
                <th>{{ i18n.t('crm.total') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (entry of lostEntries(); track entry.key) {
                <tr>
                  <td>{{ entry.key }}</td>
                  <td>{{ entry.value }}</td>
                </tr>
              }
            </tbody>
          </table>
        </section>
      }
      @if (drillItems().length) {
        <section class="card">
          <h2>{{ i18n.t('crm.drill') }} — {{ drillMetric() }}</h2>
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
                    <td>{{ formatLakh(item.totalAmount ?? item.expectedAmount) }}</td>
                    <td>
                      {{ formatDate(item.validUntilUtc || item.wonAtUtc || item.acceptedAtUtc) }}
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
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
