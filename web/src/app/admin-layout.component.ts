import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ApiService } from './api.service';
import { ErpHeaderControlsComponent } from './erp-header-controls.component';
import { I18nService } from './i18n.service';

interface NavItem {
  key: string;
  path: string;
  exact?: boolean;
  requiresPlatform?: boolean;
}

const NAV_ITEMS: NavItem[] = [
  { key: 'nav.dashboard', path: '/dashboard', exact: true },
  { key: 'nav.usersInvites', path: '/users' },
  { key: 'nav.organization', path: '/organization' },
  { key: 'nav.roles', path: '/roles' },
  { key: 'nav.configuration', path: '/configuration' },
  { key: 'nav.emailTemplates', path: '/email-queue' },
  { key: 'nav.localization', path: '/localization' },
  { key: 'nav.legal', path: '/legal' },
  { key: 'nav.workflows', path: '/workflows' },
  { key: 'nav.documents', path: '/documents' },
  { key: 'nav.numbering', path: '/numbering' },
  { key: 'nav.jobs', path: '/jobs' },
  { key: 'nav.integrations', path: '/integrations' },
  { key: 'nav.entitlements', path: '/entitlements' },
  { key: 'nav.bulk', path: '/bulk' },
  { key: 'nav.auditGov', path: '/audit' },
  { key: 'nav.support', path: '/support-access' },
  { key: 'nav.notifications', path: '/notifications' },
  { key: 'nav.modules', path: '/modules' },
  { key: 'nav.security', path: '/security' },
  { key: 'nav.platform', path: '/platform', requiresPlatform: true },
];

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ErpHeaderControlsComponent],
  template: `
    <div class="erp-shell">
      <aside class="erp-sidebar" id="erp-sidebar" [class.open]="menuOpen()">
        <div class="erp-sidebar-head">
          <a routerLink="/dashboard" class="erp-brand" (click)="closeMenu()">
            <span class="erp-brand-mark" aria-hidden="true">ERP</span>
            <span class="erp-brand-text">{{ i18n.t('app.title') }}</span>
          </a>
          <button
            type="button"
            class="erp-sidebar-close"
            (click)="closeMenu()"
            [attr.aria-label]="i18n.t('common.cancel')"
          >
            &times;
          </button>
        </div>
        <nav class="erp-nav" [attr.aria-label]="i18n.t('app.title')">
          @for (item of visibleNavItems(); track item.path) {
            <a
              [routerLink]="item.path"
              routerLinkActive="active"
              [routerLinkActiveOptions]="{ exact: item.exact ?? false }"
              (click)="closeMenu()"
            >
              <span class="erp-nav-dot" aria-hidden="true"></span>
              <span class="erp-nav-label">{{ i18n.t(item.key) }}</span>
            </a>
          }
        </nav>
      </aside>

      @if (menuOpen()) {
        <div class="erp-sidebar-backdrop" (click)="closeMenu()" aria-hidden="true"></div>
      }

      <div class="erp-main">
        <header class="erp-topbar">
          <button
            type="button"
            class="erp-menu-toggle"
            (click)="toggleMenu()"
            [attr.aria-expanded]="menuOpen()"
            aria-controls="erp-sidebar"
            [attr.aria-label]="i18n.t('common.open')"
          >
            <span></span>
            <span></span>
            <span></span>
          </button>
          <a routerLink="/dashboard" class="erp-mobile-brand">{{ i18n.t('app.title') }}</a>
          <div class="erp-topbar-actions">
            <app-erp-header-controls />
          </div>
        </header>
        <main class="erp-content">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styles: [
    `
      :host {
        display: block;
        min-height: 100vh;
      }
      .erp-shell {
        display: grid;
        grid-template-columns: 264px minmax(0, 1fr);
        min-height: 100vh;
        background: #f3f6f4;
      }
      .erp-sidebar {
        position: sticky;
        top: 0;
        align-self: start;
        height: 100vh;
        display: flex;
        flex-direction: column;
        background: #143c2a;
        color: #e7f3ec;
        z-index: 100;
        overflow-y: auto;
        overscroll-behavior: contain;
      }
      .erp-sidebar-head {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 0.5rem;
        padding: 1rem 0.9rem 0.85rem;
        border-bottom: 1px solid rgba(255, 255, 255, 0.12);
      }
      .erp-brand {
        display: flex;
        align-items: center;
        gap: 0.65rem;
        color: inherit;
        text-decoration: none;
        min-width: 0;
      }
      .erp-brand-mark {
        display: inline-grid;
        place-items: center;
        width: 2.15rem;
        height: 2.15rem;
        flex: 0 0 auto;
        border-radius: 10px;
        background: #2b8a5f;
        color: #fff;
        font-size: 0.78rem;
        font-weight: 800;
        letter-spacing: 0.04em;
      }
      .erp-brand-text {
        font-weight: 700;
        font-size: 0.98rem;
        line-height: 1.25;
        overflow-wrap: anywhere;
      }
      .erp-sidebar-close {
        display: none;
        background: rgba(255, 255, 255, 0.1);
        color: #fff;
        padding: 0.25rem 0.55rem;
        font-size: 1.25rem;
        line-height: 1;
      }
      .erp-nav {
        display: flex;
        flex-direction: column;
        gap: 0.15rem;
        padding: 0.75rem 0.6rem 1.5rem;
      }
      .erp-nav a {
        display: flex;
        align-items: center;
        gap: 0.65rem;
        color: #d7e8dd;
        text-decoration: none;
        padding: 0.62rem 0.7rem;
        border-radius: 8px;
        font-size: 0.9rem;
        line-height: 1.3;
        transition: background 0.15s ease, color 0.15s ease;
      }
      .erp-nav a:hover,
      .erp-nav a.active {
        background: rgba(255, 255, 255, 0.14);
        color: #fff;
      }
      .erp-nav a.active {
        font-weight: 700;
        box-shadow: inset 3px 0 0 #6fd39f;
      }
      .erp-nav a:focus-visible {
        outline: 2px solid #9de7be;
        outline-offset: 2px;
      }
      .erp-nav-dot {
        width: 0.4rem;
        height: 0.4rem;
        flex: 0 0 auto;
        border-radius: 999px;
        background: #6fd39f;
        opacity: 0.65;
      }
      .erp-nav a.active .erp-nav-dot {
        opacity: 1;
      }
      .erp-nav-label {
        min-width: 0;
        overflow-wrap: anywhere;
      }
      .erp-main {
        min-width: 0;
        display: flex;
        flex-direction: column;
      }
      .erp-topbar {
        position: sticky;
        top: 0;
        z-index: 50;
        display: flex;
        align-items: center;
        gap: 0.75rem;
        min-height: 4rem;
        padding: 0.55rem 1.2rem;
        background: #143c2a;
        color: #fff;
        box-shadow: 0 1px 4px rgba(0, 0, 0, 0.18);
      }
      .erp-menu-toggle {
        display: none;
        flex: 0 0 auto;
        flex-direction: column;
        justify-content: center;
        gap: 0.24rem;
        width: 2.6rem;
        height: 2.6rem;
        padding: 0.55rem;
        background: rgba(255, 255, 255, 0.12);
      }
      .erp-menu-toggle span {
        display: block;
        width: 100%;
        height: 2px;
        border-radius: 999px;
        background: #fff;
      }
      .erp-mobile-brand {
        display: none;
        color: #fff;
        text-decoration: none;
        font-weight: 700;
        min-width: 0;
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
      .erp-topbar-actions {
        flex: 1 1 auto;
        min-width: 0;
        display: flex;
        justify-content: flex-end;
      }
      .erp-content {
        width: 100%;
        max-width: 1400px;
        margin: 0 auto;
        padding: 1.25rem;
        min-width: 0;
      }
      .erp-sidebar-backdrop {
        display: none;
      }

      @media (max-width: 900px) {
        .erp-shell {
          grid-template-columns: minmax(0, 1fr);
        }
        .erp-sidebar {
          position: fixed;
          inset-block: 0;
          left: 0;
          width: min(84vw, 310px);
          transform: translateX(-102%);
          transition: transform 0.2s ease;
          box-shadow: 12px 0 30px rgba(0, 0, 0, 0.22);
        }
        .erp-sidebar.open {
          transform: translateX(0);
        }
        .erp-sidebar-close {
          display: inline-flex;
          align-items: center;
          justify-content: center;
        }
        .erp-sidebar-backdrop {
          display: block;
          position: fixed;
          inset: 0;
          z-index: 90;
          background: rgba(9, 24, 17, 0.5);
        }
        .erp-menu-toggle {
          display: inline-flex;
        }
        .erp-mobile-brand {
          display: block;
          flex: 1 1 auto;
        }
        .erp-topbar {
          padding: 0.45rem 0.75rem;
          gap: 0.5rem;
        }
        .erp-topbar-actions {
          flex: 0 1 auto;
        }
        .erp-content {
          padding: 0.75rem;
        }
      }

      @media (max-width: 560px) {
        .erp-mobile-brand {
          display: none;
        }
        .erp-topbar {
          flex-wrap: nowrap;
        }
      }
    `,
  ],
})
export class AdminLayoutComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  readonly menuOpen = signal(false);
  readonly visibleNavItems = computed(() =>
    NAV_ITEMS.filter((item) => !item.requiresPlatform || this.api.user()?.isPlatformAdmin),
  );

  ngOnInit(): void {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
  }

  toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }
}
