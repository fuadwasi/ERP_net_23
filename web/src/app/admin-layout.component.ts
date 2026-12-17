import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { RoutesService } from '@abp/ng.core';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-admin-layout',
  imports: [FormsModule, RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <div class="app-shell">
      <header class="app-header">
        <div>
          <strong>{{ i18n.t('app.title') }}</strong>
          <span class="muted">
            {{ i18n.t('dashboard.welcome') }} {{ api.user()?.displayName }}
            @if (selectedTenantLabel()) {
              · {{ selectedTenantLabel() }}
            }
          </span>
        </div>
        <div class="header-actions">
          @if (memberships().length > 1) {
            <label class="inline-label" for="tenant-switcher">{{ i18n.t('dashboard.tenant') }}</label>
            <select
              id="tenant-switcher"
              class="inline-select"
              [ngModel]="api.tenantId()"
              (ngModelChange)="switchTenant($event)"
              aria-label="Tenant switcher"
            >
              @for (m of memberships(); track m.tenantId) {
                <option [value]="m.tenantId">{{ m.tenantName }} ({{ m.tenantCode }})</option>
              }
            </select>
          }
          <button type="button" class="secondary" (click)="i18n.toggle()">
            {{ i18n.t('common.languageSwitch') }}
          </button>
          <button type="button" class="secondary" (click)="refresh()">
            {{ i18n.t('dashboard.refresh') }}
          </button>
          <button type="button" class="secondary" (click)="logout()">
            {{ i18n.t('auth.signOut') }}
          </button>
        </div>
      </header>
      <div class="layout">
        <nav class="sidebar" aria-label="Primary">
          @for (route of visibleRoutes(); track route.name) {
            <a [routerLink]="route.path" routerLinkActive="active">{{ i18n.t(route.name) }}</a>
          }
        </nav>
        <main class="content">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
})
export class AdminLayoutComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly routesService = inject(RoutesService);
  readonly memberships = signal<MembershipInfo[]>([]);
  readonly visibleRoutes = computed(() =>
    this.routesService.flat
      .filter((route) => !route.invisible && (route.name !== 'nav.platform' || this.api.user()?.isPlatformAdmin))
      .sort((a, b) => (a.order ?? 0) - (b.order ?? 0)),
  );

  async ngOnInit(): Promise<void> {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
    try {
      const list = await this.api.memberships();
      this.memberships.set(list);
    } catch {
      this.memberships.set([]);
    }
  }

  selectedTenantLabel(): string {
    const current = this.api.tenantId();
    if (!current) return '';
    const match = this.memberships().find((m) => m.tenantId === current);
    return match ? `${match.tenantName} (${match.tenantCode})` : '';
  }

  async switchTenant(tenantId: string): Promise<void> {
    if (!tenantId || tenantId === this.api.tenantId()) return;
    try {
      await this.api.selectTenant(tenantId);
      window.location.reload();
    } catch {
      /* keep previous tenant on failure */
    }
  }

  refresh(): void {
    window.location.reload();
  }

  async logout(): Promise<void> {
    await this.api.logout();
    await this.router.navigateByUrl('/login');
  }
}
