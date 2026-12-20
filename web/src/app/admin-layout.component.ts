import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ApiService } from './api.service';
import { ErpHeaderControlsComponent } from './erp-header-controls.component';
import { I18nService } from './i18n.service';
import { ThemeService } from './theme.service';

interface NavItem {
  key: string;
  path: string;
  exact?: boolean;
  requiresPlatform?: boolean;
  permission?: string;
  children?: NavItem[];
}

const CRM_NAV_ITEMS: NavItem[] = [
  {
    key: 'nav.crmDashboard',
    path: '/crm/dashboard',
    exact: true,
    permission: 'crm.dashboard.director',
  },
  { key: 'nav.crmDeals', path: '/crm/deals', permission: 'crm.deals.read' },
  { key: 'nav.crmQuotations', path: '/crm/quotations', permission: 'crm.quotations.read' },
  { key: 'nav.crmApprovals', path: '/crm/approvals', permission: 'crm.quotations.approve' },
  {
    key: 'nav.crmReference',
    path: '/crm/reference',
    exact: true,
    permission: 'crm.customers.manage',
  },
  {
    key: 'nav.crmCustomers',
    path: '/crm/reference/customers',
    permission: 'crm.customers.manage',
  },
  {
    key: 'nav.crmProducts',
    path: '/crm/reference/products',
    permission: 'crm.products.manage',
  },
  {
    key: 'nav.crmPriceLists',
    path: '/crm/reference/price-lists',
    permission: 'crm.price_lists.manage',
  },
  {
    key: 'nav.crmSalespeople',
    path: '/crm/reference/salespeople',
    permission: 'crm.salespeople.manage',
  },
  {
    key: 'nav.crmImport',
    path: '/crm/reference/import',
    permission: 'crm.demo_data.manage',
  },
  {
    key: 'nav.crmSettings',
    path: '/crm/reference/settings',
    permission: 'crm.settings.manage',
  },
];

const NAV_ITEMS: NavItem[] = [
  { key: 'nav.myWorkspace', path: '/me' },
  { key: 'nav.dashboard', path: '/dashboard', exact: true, permission: 'users.manage' },
  { key: 'nav.companyProfile', path: '/company-profile', permission: 'config.read' },
  { key: 'nav.usersInvites', path: '/users', permission: 'users.read' },
  { key: 'nav.organization', path: '/organization', permission: 'organization.read' },
  { key: 'nav.roles', path: '/roles', permission: 'authorization.read' },
  { key: 'nav.configuration', path: '/configuration', permission: 'config.read' },
  { key: 'nav.emailTemplates', path: '/email-queue', permission: 'communication.email.queue.read' },
  { key: 'nav.localization', path: '/localization', permission: 'localization.read' },
  { key: 'nav.legal', path: '/legal', permission: 'legal.read' },
  { key: 'nav.workflows', path: '/workflows', permission: 'workflow.read' },
  { key: 'nav.documents', path: '/documents', permission: 'documents.read' },
  { key: 'nav.numbering', path: '/numbering', permission: 'numbering.manage' },
  { key: 'nav.jobs', path: '/jobs', permission: 'jobs.manage' },
  { key: 'nav.integrations', path: '/integrations', permission: 'integrations.manage' },
  { key: 'nav.entitlements', path: '/entitlements', permission: 'entitlements.manage' },
  { key: 'nav.bulk', path: '/bulk', permission: 'imports.manage' },
  { key: 'nav.auditGov', path: '/audit', permission: 'audit.read' },
  { key: 'nav.eventLogs', path: '/event-logs', permission: 'audit.read' },
  { key: 'nav.support', path: '/support-access', permission: 'support.access.manage' },
  { key: 'nav.crm', path: '/crm', children: CRM_NAV_ITEMS },
  { key: 'nav.notifications', path: '/notifications' },
  { key: 'nav.modules', path: '/modules', permission: 'modules.manage' },
  { key: 'nav.security', path: '/security' },
  { key: 'nav.platform', path: '/platform', requiresPlatform: true },
];

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ErpHeaderControlsComponent, FormsModule],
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
          @for (item of visibleNavItems(); track item.key) {
            @if (item.children?.length) {
              <div class="erp-nav-group" [class.active]="isGroupActive(item)">
                <button
                  type="button"
                  class="erp-nav-group-toggle"
                  [attr.aria-expanded]="isExpanded(item.key)"
                  [attr.aria-controls]="'nav-group-' + item.key"
                  (click)="toggleGroup(item.key)"
                >
                  <span class="erp-nav-group-icon" aria-hidden="true">C</span>
                  <span class="erp-nav-group-label">{{ i18n.t(item.key) }}</span>
                  <span class="erp-nav-chevron" aria-hidden="true">{{
                    isExpanded(item.key) ? '▾' : '▸'
                  }}</span>
                </button>
                @if (isExpanded(item.key)) {
                  <div class="erp-subnav" [id]="'nav-group-' + item.key">
                    @for (child of item.children; track child.path) {
                      <a
                        [routerLink]="child.path"
                        routerLinkActive="active"
                        [routerLinkActiveOptions]="{ exact: child.exact ?? false }"
                        (click)="closeMenu()"
                      >
                        <span class="erp-nav-dot" aria-hidden="true"></span>
                        <span class="erp-nav-label">{{ i18n.t(child.key) }}</span>
                      </a>
                    }
                  </div>
                }
              </div>
            } @else {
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
          <form (ngSubmit)="globalSearch()" class="erp-global-search" role="search">
            <input
              name="globalSearch"
              [(ngModel)]="globalSearchQuery"
              [placeholder]="i18n.t('header.searchPlaceholder')"
              [attr.aria-label]="i18n.t('header.globalSearch')"
            />
            <button type="submit" class="secondary">{{ i18n.t('common.search') }}</button>
          </form>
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
        background: var(--erp-bg);
      }
      .erp-sidebar {
        position: sticky;
        top: 0;
        align-self: start;
        height: 100vh;
        display: flex;
        flex-direction: column;
        background: var(--erp-sidebar);
        color: var(--erp-sidebar-text);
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
        border-bottom: 1px solid color-mix(in srgb, var(--erp-sidebar-text) 18%, transparent);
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
        background: var(--erp-accent);
        color: var(--erp-sidebar);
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
        background: color-mix(in srgb, var(--erp-sidebar-text) 14%, transparent);
        color: var(--erp-primary-contrast);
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
        color: var(--erp-sidebar-text);
        text-decoration: none;
        padding: 0.62rem 0.7rem;
        border-radius: 8px;
        font-size: 0.9rem;
        line-height: 1.3;
        transition:
          background 0.15s ease,
          color 0.15s ease;
      }
      .erp-nav a:hover,
      .erp-nav a.active {
        background: var(--erp-sidebar-active);
        color: var(--erp-primary-contrast);
      }
      .erp-nav a.active {
        font-weight: 700;
        box-shadow: inset 3px 0 0 var(--erp-accent);
      }
      .erp-nav a:focus-visible {
        outline: 2px solid var(--erp-accent);
        outline-offset: 2px;
      }
      .erp-nav-dot {
        width: 0.4rem;
        height: 0.4rem;
        flex: 0 0 auto;
        border-radius: 999px;
        background: var(--erp-accent);
        opacity: 0.65;
      }
      .erp-nav a.active .erp-nav-dot {
        opacity: 1;
      }
      .erp-nav-label {
        min-width: 0;
        overflow-wrap: anywhere;
      }
      .erp-nav-group {
        display: flex;
        flex-direction: column;
        gap: 0.12rem;
        margin: 0.15rem 0;
      }
      .erp-nav-group-toggle {
        display: flex;
        align-items: center;
        gap: 0.65rem;
        width: 100%;
        padding: 0.62rem 0.7rem;
        border-radius: 8px;
        background: transparent;
        color: var(--erp-sidebar-text);
        font-size: 0.9rem;
        font-weight: 600;
        text-align: left;
      }
      .erp-nav-group-toggle:hover,
      .erp-nav-group.active .erp-nav-group-toggle {
        background: var(--erp-sidebar-active);
        color: var(--erp-primary-contrast);
      }
      .erp-nav-group-toggle:focus-visible {
        outline: 2px solid var(--erp-accent);
        outline-offset: 2px;
      }
      .erp-nav-group-icon {
        display: inline-grid;
        place-items: center;
        width: 1.55rem;
        height: 1.55rem;
        flex: 0 0 auto;
        border-radius: 7px;
        background: color-mix(in srgb, var(--erp-accent) 26%, transparent);
        color: var(--erp-accent);
        font-size: 0.68rem;
        font-weight: 800;
        letter-spacing: 0.02em;
      }
      .erp-nav-group-label {
        min-width: 0;
        flex: 1 1 auto;
      }
      .erp-nav-chevron {
        flex: 0 0 auto;
        font-size: 0.72rem;
        opacity: 0.75;
      }
      .erp-subnav {
        display: flex;
        flex-direction: column;
        gap: 0.1rem;
        margin: 0.05rem 0 0.35rem 0.95rem;
        padding-left: 0.65rem;
        border-left: 1px solid color-mix(in srgb, var(--erp-sidebar-text) 22%, transparent);
      }
      .erp-subnav a {
        padding: 0.46rem 0.62rem;
        font-size: 0.84rem;
        border-radius: 7px;
      }
      .erp-subnav .erp-nav-dot {
        width: 0.32rem;
        height: 0.32rem;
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
        background: var(--erp-sidebar);
        color: var(--erp-primary-contrast);
        box-shadow: 0 1px 4px var(--erp-shadow);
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
        background: color-mix(in srgb, var(--erp-sidebar-text) 16%, transparent);
      }
      .erp-menu-toggle span {
        display: block;
        width: 100%;
        height: 2px;
        border-radius: 999px;
        background: var(--erp-sidebar-text);
      }
      .erp-mobile-brand {
        display: none;
        color: var(--erp-primary-contrast);
        text-decoration: none;
        font-weight: 700;
        min-width: 0;
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
      .erp-global-search {
        display: flex;
        gap: 0.4rem;
        align-items: center;
        margin-left: auto;
      }
      .erp-global-search input {
        min-width: 180px;
        padding: 0.35rem 0.55rem;
        border: 1px solid var(--erp-input-border);
        border-radius: 8px;
        background: var(--erp-surface);
        color: var(--erp-text);
      }
      .erp-topbar-actions {
        flex: 1 1 auto;
        min-width: 0;
        display: flex;
        justify-content: flex-end;
      }
      .erp-content {
        width: 100%;
        max-width: 1720px;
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
          background: rgba(10, 8, 6, 0.55);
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

      @media (max-width: 720px) {
        .erp-topbar {
          flex-wrap: wrap;
          row-gap: 0.45rem;
        }
        .erp-global-search {
          order: 5;
          flex: 1 1 100%;
          margin-left: 0;
        }
        .erp-global-search input {
          min-width: 0;
          flex: 1 1 auto;
        }
        .erp-topbar-actions {
          flex: 1 1 auto;
        }
      }

      @media (max-width: 560px) {
        .erp-mobile-brand {
          display: none;
        }
      }
    `,
  ],
})
export class AdminLayoutComponent implements OnInit, OnDestroy {
  readonly i18n = inject(I18nService);
  private readonly theme = inject(ThemeService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  readonly menuOpen = signal(false);
  readonly permissions = signal<string[] | null>(null);
  readonly currentUrl = signal(this.router.url);
  readonly expandedGroups = signal<Record<string, boolean>>({ 'nav.crm': true });
  private navSub?: Subscription;
  globalSearchQuery = '';

  private isAllowed(item: NavItem, perms: string[] | null): boolean {
    if (item.requiresPlatform && !this.api.user()?.isPlatformAdmin) return false;
    if (!item.permission) return true;
    if (perms === null) return false;
    return perms.includes(item.permission);
  }

  readonly visibleNavItems = computed(() => {
    const perms = this.permissions();
    return NAV_ITEMS.map((item) =>
      item.children
        ? { ...item, children: item.children.filter((child) => this.isAllowed(child, perms)) }
        : item,
    ).filter((item) => (item.children ? item.children.length > 0 : this.isAllowed(item, perms)));
  });

  ngOnInit(): void {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
    void this.theme.loadRemote();
    void this.loadPermissions();
    this.navSub = this.router.events.subscribe((event) => {
      if (event instanceof NavigationEnd) {
        this.currentUrl.set(event.urlAfterRedirects);
        if (event.urlAfterRedirects.startsWith('/crm')) {
          this.expandedGroups.update((groups) => ({ ...groups, 'nav.crm': true }));
        }
        this.closeMenu();
      }
    });
  }

  ngOnDestroy(): void {
    this.navSub?.unsubscribe();
  }

  private async loadPermissions(): Promise<void> {
    try {
      const workspace: any = await this.api.getMyWorkspace();
      this.permissions.set(Array.isArray(workspace?.permissions) ? workspace.permissions : []);
    } catch {
      this.permissions.set([]);
    }
  }

  isExpanded(key: string): boolean {
    return this.expandedGroups()[key] ?? false;
  }

  toggleGroup(key: string): void {
    this.expandedGroups.update((groups) => ({ ...groups, [key]: !(groups[key] ?? false) }));
  }

  isGroupActive(item: NavItem): boolean {
    return this.currentUrl().startsWith(item.path);
  }

  toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  globalSearch(): void {
    const q = this.globalSearchQuery.trim();
    if (!q) return;
    void this.router.navigate(['/search'], { queryParams: { q } });
  }
}
