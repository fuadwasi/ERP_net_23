import { Component, OnInit, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-plans',
  imports: [PagerComponent],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformPlans') }}</h1>
        <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }
      <section class="card">
        <p class="muted">Plans visible via tenant registry: Standard (max 100 users), Enterprise (max 10,000 users).</p>
        <table>
          <thead><tr><th>Tenant</th><th>Plan</th><th>Max users</th><th>{{ i18n.t('common.status') }}</th></tr></thead>
          <tbody>
            @for (t of tenants(); track t.id) {
              <tr><td>{{ t.code }}</td><td>{{ t.planCode }}</td><td>{{ t.maxUsers }}</td><td>{{ t.status }}</td></tr>
            } @empty {
              <tr><td colspan="4" class="muted">{{ i18n.t('common.noData') }}</td></tr>
            }
          </tbody>
        </table>
        <app-pager [page]="page()" [pageSize]="pageSize()" [totalCount]="totalCount()" (pageChange)="changePage($event)" />
      </section>
    </div>
  `,
})
export class PlatformPlansComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly tenantsProxy = inject(TenantsService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly tenants = signal<any[]>([]);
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
      const result: any = await firstValueFrom(this.tenantsProxy.getPlatformTenants(this.page(), this.pageSize()));
      if (Array.isArray(result)) {
        this.tenants.set(result);
        this.totalCount.set(result.length);
      } else {
        this.tenants.set(result?.items ?? []);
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
