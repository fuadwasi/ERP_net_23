import { Component, OnInit, inject, provideAppInitializer, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { NavItemsService } from '@abp/ng.theme.shared';
import { firstValueFrom } from 'rxjs';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';

@Component({
  selector: 'app-erp-header-controls',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="erp-header-controls">
      <span class="erp-welcome">
        {{ i18n.t('dashboard.welcome') }} {{ api.user()?.displayName }}
      </span>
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
      @if (api.tenantId()) {
        <a
          class="erp-notification-link"
          routerLink="/notifications"
          [attr.aria-label]="
            unreadCount() > 0
              ? i18n.t('header.notifications') + ' (' + unreadCount() + ')'
              : i18n.t('header.notifications')
          "
        >
          <span class="erp-bell" aria-hidden="true">&#128276;</span>
          <span class="erp-notification-text">{{ i18n.t('header.notifications') }}</span>
          @if (unreadCount() > 0) {
            <span class="erp-notification-badge">{{ unreadCount() }}</span>
          }
        </a>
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
  `,
  styles: [
    `
      :host {
        display: flex;
        align-items: center;
        justify-content: flex-end;
        width: 100%;
        min-width: 0;
      }
      .erp-header-controls {
        display: flex;
        gap: 0.5rem;
        align-items: center;
        justify-content: flex-end;
        flex-wrap: wrap;
        padding: 0.35rem 0;
        min-width: 0;
      }
      .erp-header-controls select {
        width: auto;
        margin: 0;
        padding: 0.45rem 0.6rem;
      }
      .erp-header-controls .inline-label {
        color: inherit;
        font-size: 0.8rem;
        margin: 0;
      }
      .erp-header-controls .erp-welcome {
        color: inherit;
        font-size: 0.85rem;
        white-space: nowrap;
      }
      .erp-header-controls button {
        padding: 0.45rem 0.7rem;
        font-size: 0.85rem;
        white-space: nowrap;
      }
      .erp-notification-link {
        position: relative;
        display: inline-flex;
        align-items: center;
        gap: 0.35rem;
        padding: 0.42rem 0.65rem;
        border: 1px solid color-mix(in srgb, currentColor 30%, transparent);
        border-radius: 8px;
        color: inherit;
        text-decoration: none;
        font-size: 0.85rem;
        white-space: nowrap;
      }
      .erp-notification-link:hover,
      .erp-notification-link:focus-visible {
        background: color-mix(in srgb, currentColor 12%, transparent);
      }
      .erp-notification-badge {
        min-width: 1.25rem;
        height: 1.25rem;
        padding: 0 0.3rem;
        border-radius: 999px;
        display: inline-grid;
        place-items: center;
        background: var(--erp-accent);
        color: var(--erp-sidebar);
        font-size: 0.72rem;
        font-weight: 800;
        line-height: 1;
      }
      @media (max-width: 720px) {
        .erp-header-controls {
          gap: 0.35rem;
          flex-wrap: nowrap;
        }
        .erp-header-controls .erp-welcome,
        .erp-header-controls .inline-label,
        .erp-notification-text {
          display: none;
        }
        .erp-header-controls button,
        .erp-notification-link {
          padding: 0.4rem 0.55rem;
          font-size: 0.8rem;
        }
      }
    `,
  ],
})
export class ErpHeaderControlsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly authProxy = inject(AbpAuthService);
  readonly memberships = signal<MembershipInfo[]>([]);
  readonly unreadCount = signal(0);

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadMemberships(), this.loadUnreadNotifications()]);
  }

  private async loadMemberships(): Promise<void> {
    try {
      const memberships = await firstValueFrom(this.authProxy.getAuthMemberships());
      this.memberships.set(Array.isArray(memberships) ? (memberships as MembershipInfo[]) : []);
    } catch {
      this.memberships.set([]);
    }
  }

  private async loadUnreadNotifications(): Promise<void> {
    if (!this.api.tenantId()) return;
    try {
      const result = await this.api.get<any>('/notifications');
      const items = Array.isArray(result) ? result : (result?.items ?? []);
      this.unreadCount.set(
        items.filter((n: any) => String(n?.status ?? '').toLowerCase() === 'unread').length,
      );
    } catch {
      this.unreadCount.set(0);
    }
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

export const ERP_NAV_ITEMS_PROVIDER = provideAppInitializer(() => {
  const navItems = inject(NavItemsService);
  // ERP owns its language switch and session controls through the legacy
  // i18n/auth services; remove the duplicate ABP theme basic widgets.
  navItems.removeItem('Theme.LanguagesComponent');
  navItems.removeItem('Theme.CurrentUserComponent');
  navItems.addItems([
    { id: 'Erp.HeaderControls', order: 90, component: ErpHeaderControlsComponent },
  ]);
});
