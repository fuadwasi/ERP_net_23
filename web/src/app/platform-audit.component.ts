import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-audit',
  imports: [PagerComponent, FormsModule],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformAudit') }}</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }
      <section class="card">
        <form (ngSubmit)="applyFilters()" class="form-grid">
          <label>Action<input name="platformAuditAction" [(ngModel)]="action" /></label>
          <label>Actor user ID<input name="platformAuditActor" [(ngModel)]="actor" /></label>
          <label
            >Outcome<select name="platformAuditOutcome" [(ngModel)]="outcome">
              <option value="">All</option>
              <option>Success</option>
              <option>Denied</option>
              <option>Failed</option>
            </select></label
          >
          <label
            >From (UTC)<input name="platformAuditFrom" type="datetime-local" [(ngModel)]="fromUtc"
          /></label>
          <label
            >To (UTC)<input name="platformAuditTo" type="datetime-local" [(ngModel)]="toUtc"
          /></label>
          <label>Search<input name="platformAuditSearch" [(ngModel)]="search" /></label>
          <label
            >Page size<select
              name="platformAuditPageSize"
              [ngModel]="pageSize()"
              (ngModelChange)="changePageSize($event)"
            >
              <option [ngValue]="10">10</option>
              <option [ngValue]="20">20</option>
              <option [ngValue]="50">50</option>
            </select></label
          >
          <div><button type="submit">Filter</button></div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>#</th>
                <th>Scope</th>
                <th>Action</th>
                <th>Resource</th>
                <th>Actor</th>
                <th>Outcome</th>
                <th>Details</th>
                <th>Time (UTC)</th>
              </tr>
            </thead>
            <tbody>
              @for (a of audit(); track a.id) {
                <tr>
                  <td>{{ a.sequenceNumber }}</td>
                  <td>{{ a.tenantId ? 'Tenant' : 'Platform' }}</td>
                  <td>{{ a.action }}</td>
                  <td>{{ a.resourceType }} {{ a.resourceId }}</td>
                  <td>{{ a.actorUserId || 'system' }}</td>
                  <td>{{ a.outcome }}</td>
                  <td>{{ a.detailsJson }}</td>
                  <td>{{ a.occurredAtUtc }}</td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8" class="muted">{{ i18n.t('common.noData') }}</td>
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
export class PlatformAuditComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly tenantsProxy = inject(TenantsService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly audit = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly totalCount = signal(0);
  action = '';
  actor = '';
  outcome = '';
  fromUtc = '';
  toUtc = '';
  search = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  applyFilters(): void {
    this.page.set(1);
    void this.load();
  }
  changePageSize(size: number): void {
    this.pageSize.set(Number(size) || 20);
    this.page.set(1);
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const from = this.fromUtc ? new Date(this.fromUtc).toISOString() : undefined;
      const to = this.toUtc ? new Date(this.toUtc).toISOString() : undefined;
      const hasFilters = !!(this.action || this.actor || this.outcome || from || to || this.search);
      const result: any = hasFilters
        ? await firstValueFrom(
            this.tenantsProxy.getPlatformAudit(
              this.page(),
              this.pageSize(),
              this.action || undefined,
              this.actor || undefined,
              this.outcome || undefined,
              from,
              to,
              this.search || undefined,
            ),
          )
        : await firstValueFrom(this.tenantsProxy.getPlatformAudit(this.page(), this.pageSize()));
      if (Array.isArray(result)) {
        this.audit.set(result);
        this.totalCount.set(result.length);
      } else {
        this.audit.set(result?.items ?? []);
        this.totalCount.set(Number(result?.totalCount ?? 0));
      }
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }
}
