import { Component, OnInit, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-audit',
  imports: [PagerComponent],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformAudit') }}</h1>
        <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }
      <section class="card">
        <table>
          <thead><tr><th>#</th><th>Action</th><th>Resource</th><th>Outcome</th><th>Time (UTC)</th></tr></thead>
          <tbody>
            @for (a of audit(); track a.id) {
              <tr><td>{{ a.sequenceNumber }}</td><td>{{ a.action }}</td><td>{{ a.resourceType }}</td><td>{{ a.outcome }}</td><td>{{ a.occurredAtUtc }}</td></tr>
            } @empty {
              <tr><td colspan="5" class="muted">{{ i18n.t('common.noData') }}</td></tr>
            }
          </tbody>
        </table>
        <app-pager [page]="page()" [pageSize]="pageSize()" [totalCount]="totalCount()" (pageChange)="changePage($event)" />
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

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(this.tenantsProxy.getPlatformAudit(this.page(), this.pageSize()));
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
