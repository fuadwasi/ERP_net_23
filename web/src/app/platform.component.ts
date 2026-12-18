import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { ModulesService } from './proxy/api/modules.service';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform',
  imports: [RouterLink],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platform') }}</h1>
        <button type="button" class="secondary" (click)="refresh()">
          {{ i18n.t('dashboard.refresh') }}
        </button>
      </header>
      <p class="muted">{{ i18n.t('dashboard.platformOnly') }}</p>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }
      <section class="summary-grid" aria-label="platform summary">
        <article class="card">
          <h2>{{ i18n.t('nav.platformTenants') }}</h2>
          <p class="big">{{ tenantCount() }}</p>
          <a routerLink="/platform/tenants">{{ i18n.t('common.open') }}</a>
        </article>
        <article class="card">
          <h2>{{ i18n.t('nav.platformModules') }}</h2>
          <p class="big">{{ moduleCount() }}</p>
          <a routerLink="/platform/modules">{{ i18n.t('common.open') }}</a>
        </article>
        <article class="card">
          <h2>{{ i18n.t('nav.platformAudit') }}</h2>
          <p class="big">{{ auditCount() }}</p>
          <a routerLink="/platform/audit">{{ i18n.t('common.open') }}</a>
        </article>
        <article class="card">
          <h2>{{ i18n.t('nav.platformMonitoring') }}</h2>
          <p class="muted">{{ i18n.t('dashboard.platformOnly') }}</p>
          <a routerLink="/platform/monitoring">{{ i18n.t('common.open') }}</a>
        </article>
      </section>
    </div>
  `,
})
export class PlatformComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly tenantsProxy = inject(TenantsService);
  private readonly modulesProxy = inject(ModulesService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly tenantCount = signal(0);
  readonly moduleCount = signal(0);
  readonly auditCount = signal(0);

  async ngOnInit(): Promise<void> {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const [tenants, modules, audit] = await Promise.all([
        firstValueFrom(this.tenantsProxy.getPlatformTenants(1, 1)).catch(() => null),
        firstValueFrom(this.modulesProxy.getModules(1, 1)).catch(() => null),
        firstValueFrom(this.tenantsProxy.getPlatformAudit(1, 1)).catch(() => null),
      ]);
      this.tenantCount.set(this.countOf(tenants));
      this.moduleCount.set(this.countOf(modules));
      this.auditCount.set(this.countOf(audit));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  private countOf(value: any): number {
    if (Array.isArray(value)) return value.length;
    return Number(value?.totalCount ?? value?.items?.length ?? 0);
  }
}
