import { Component, OnInit, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { ModulesService } from './proxy/api/modules.service';

@Component({
  selector: 'app-platform-modules',
  imports: [PagerComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformModules') }}</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }
      <section class="card">
        <p class="muted">
          Global enable/disable applies to all tenants. A globally disabled module cannot be enabled
          per tenant.
        </p>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>{{ i18n.t('common.module') }}</th>
                <th>{{ i18n.t('common.name') }}</th>
                <th>Version</th>
                <th>Core compatibility</th>
                <th>Global status</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (m of modules(); track m.moduleId) {
                <tr>
                  <td>{{ m.moduleId }}</td>
                  <td>{{ m.displayName }}</td>
                  <td>{{ m.version }}</td>
                  <td>{{ m.coreCompatibilityRange }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-enabled]="m.isEnabledByDefault"
                      [class.status-disabled]="!m.isEnabledByDefault"
                      >{{ m.isEnabledByDefault ? 'Enabled' : 'Disabled' }}</span
                    >
                  </td>
                  <td class="actions">
                    @if (m.isEnabledByDefault) {
                      <button type="button" class="secondary" (click)="toggleGlobal(m, false)">
                        Disable globally
                      </button>
                    } @else {
                      <button type="button" (click)="toggleGlobal(m, true)">Enable globally</button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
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
export class PlatformModulesComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly modulesProxy = inject(ModulesService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly modules = signal<any[]>([]);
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
      const result: any = await firstValueFrom(
        this.modulesProxy.getModules(this.page(), this.pageSize()),
      );
      if (Array.isArray(result)) {
        this.modules.set(result);
        this.totalCount.set(result.length);
      } else {
        this.modules.set(result?.items ?? []);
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

  async toggleGlobal(module: any, enabled: boolean): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        enabled
          ? this.modulesProxy.postModulesByModuleIdGlobalEnable(module.moduleId)
          : this.modulesProxy.postModulesByModuleIdGlobalDisable(module.moduleId),
      );
      this.message.set(`${module.moduleId} globally ${enabled ? 'enabled' : 'disabled'}`);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
