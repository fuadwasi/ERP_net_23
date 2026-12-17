import { Component, OnInit, inject, provideAppInitializer, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { NavItemsService } from '@abp/ng.theme.shared';
import { firstValueFrom } from 'rxjs';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';

@Component({
  selector: 'app-erp-header-controls',
  imports: [FormsModule],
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
      @media (max-width: 720px) {
        .erp-header-controls {
          gap: 0.35rem;
          flex-wrap: nowrap;
        }
        .erp-header-controls .erp-welcome,
        .erp-header-controls .inline-label {
          display: none;
        }
        .erp-header-controls button {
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

  async ngOnInit(): Promise<void> {
    try {
      const memberships = await firstValueFrom(this.authProxy.getAuthMemberships());
      this.memberships.set(Array.isArray(memberships) ? (memberships as MembershipInfo[]) : []);
    } catch {
      this.memberships.set([]);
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
