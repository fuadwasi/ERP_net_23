import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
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
          <a routerLink="/dashboard" routerLinkActive="active">{{ i18n.t('nav.dashboard') }}</a>
          <a routerLink="/users" routerLinkActive="active">{{ i18n.t('nav.usersInvites') }}</a>
          <a routerLink="/organization" routerLinkActive="active">{{ i18n.t('nav.organization') }}</a>
          <a routerLink="/roles" routerLinkActive="active">{{ i18n.t('nav.roles') }}</a>
          <a routerLink="/configuration" routerLinkActive="active">{{ i18n.t('nav.configuration') }}</a>
          <a routerLink="/email-queue" routerLinkActive="active">{{ i18n.t('nav.emailTemplates') }}</a>
          <a routerLink="/localization" routerLinkActive="active">{{ i18n.t('nav.localization') }}</a>
          <a routerLink="/legal" routerLinkActive="active">{{ i18n.t('nav.legal') }}</a>
          <a routerLink="/workflows" routerLinkActive="active">{{ i18n.t('nav.workflows') }}</a>
          <a routerLink="/documents" routerLinkActive="active">{{ i18n.t('nav.documents') }}</a>
          <a routerLink="/numbering" routerLinkActive="active">{{ i18n.t('nav.numbering') }}</a>
          <a routerLink="/jobs" routerLinkActive="active">{{ i18n.t('nav.jobs') }}</a>
          <a routerLink="/integrations" routerLinkActive="active">{{ i18n.t('nav.integrations') }}</a>
          <a routerLink="/entitlements" routerLinkActive="active">{{ i18n.t('nav.entitlements') }}</a>
          <a routerLink="/bulk" routerLinkActive="active">{{ i18n.t('nav.bulk') }}</a>
          <a routerLink="/audit" routerLinkActive="active">{{ i18n.t('nav.auditGov') }}</a>
          <a routerLink="/support-access" routerLinkActive="active">{{ i18n.t('nav.support') }}</a>
          <a routerLink="/notifications" routerLinkActive="active">{{ i18n.t('nav.notifications') }}</a>
          <a routerLink="/modules" routerLinkActive="active">{{ i18n.t('nav.modules') }}</a>
          <a routerLink="/security" routerLinkActive="active">{{ i18n.t('nav.security') }}</a>
          @if (api.user()?.isPlatformAdmin) {
            <a routerLink="/platform" routerLinkActive="active">{{ i18n.t('nav.platform') }}</a>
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
  readonly memberships = signal<MembershipInfo[]>([]);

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
