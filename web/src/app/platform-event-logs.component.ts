import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { ApiService } from './api.service';
import { PagerComponent } from './pager.component';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-platform-event-logs',
  imports: [RouterLink, FormsModule, PagerComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.eventLogs') }}</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      <section class="card">
        <p class="muted">
          Global issues (TenantId empty) are visible to the Platform Admin. Tenant-specific entries
          are visible to that tenant's admin only.
        </p>
        <form (ngSubmit)="applyFilters()" class="form-grid">
          <label
            >Severity
            <select name="severity" [(ngModel)]="severity">
              <option value="">All severities</option>
              <option>Info</option>
              <option>Warning</option>
              <option>Error</option>
            </select>
          </label>
          <label
            >From (UTC)<input name="fromUtc" type="datetime-local" [(ngModel)]="fromUtc"
          /></label>
          <label>To (UTC)<input name="toUtc" type="datetime-local" [(ngModel)]="toUtc" /></label>
          <label
            >Page size
            <select name="pageSize" [ngModel]="pageSize()" (ngModelChange)="changePageSize($event)">
              <option [ngValue]="20">20</option>
              <option [ngValue]="50">50</option>
              <option [ngValue]="100">100</option>
            </select>
          </label>
          <div><button type="submit">Filter</button></div>
        </form>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>Time (UTC)</th>
                <th>Scope</th>
                <th>Severity</th>
                <th>Source</th>
                <th>Event</th>
                <th>Message</th>
                <th>Correlation</th>
                <th>Details</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (l of logs(); track l.id) {
                <tr>
                  <td>{{ l.occurredAtUtc }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-pending]="l.isGlobal"
                      [class.status-active]="!l.isGlobal"
                      >{{ l.isGlobal ? 'Global' : 'Tenant' }}</span
                    >
                  </td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-failed]="l.severity === 'Error'"
                      [class.status-suspended]="l.severity === 'Warning'"
                      >{{ l.severity }}</span
                    >
                  </td>
                  <td>{{ l.source }}</td>
                  <td>{{ l.eventType }}</td>
                  <td>{{ l.message }}</td>
                  <td>{{ l.correlationId || '-' }}</td>
                  <td style="max-width: 320px; word-break: break-word">
                    <code style="font-size: .75rem">{{ l.detailsJson }}</code>
                  </td>
                  <td>
                    <a
                      [routerLink]="
                        apiService.user()?.isPlatformAdmin
                          ? ['/platform/event-logs', l.id]
                          : ['/event-logs', l.id]
                      "
                      ><button type="button" class="secondary">View</button></a
                    >
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="9" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pager
          [page]="page()"
          [pageSize]="pageSize()"
          [totalCount]="total()"
          (pageChange)="changePage($event)"
        />
      </section>
    </div>
  `,
})
export class PlatformEventLogsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(PlatformAdminService);
  readonly apiService = inject(ApiService);
  readonly error = signal('');
  readonly logs = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly total = signal(0);
  severity = '';
  fromUtc = '';
  toUtc = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  applyFilters(): void {
    this.page.set(1);
    void this.load();
  }
  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }
  changePageSize(size: number): void {
    this.pageSize.set(Number(size) || 20);
    this.page.set(1);
    void this.load();
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const from = this.fromUtc ? new Date(this.fromUtc).toISOString() : undefined;
      const to = this.toUtc ? new Date(this.toUtc).toISOString() : undefined;
      const args = [
        500,
        this.page(),
        this.pageSize(),
        this.severity || undefined,
        from,
        to,
      ] as const;
      const result: any = this.apiService.user()?.isPlatformAdmin
        ? await firstValueFrom(this.api.getPlatformEventLogs(...args))
        : await firstValueFrom(this.api.getTenantEventLogs(...args));
      if (Array.isArray(result)) {
        this.logs.set(result);
        this.total.set(result.length);
      } else {
        this.logs.set(result?.items ?? []);
        this.total.set(Number(result?.totalCount ?? 0));
      }
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
