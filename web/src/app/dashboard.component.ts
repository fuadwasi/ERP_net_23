import { Component, OnInit, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <div class="app-shell">
      <header class="app-header">
        <div>
          <strong>{{ i18n.t('app.title') }}</strong>
          <span class="muted">
            · {{ i18n.t('dashboard.welcome') }} {{ api.user()?.displayName }}</span
          >
        </div>
        <div class="header-actions">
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
          <a routerLink="/dashboard" class="active">{{ i18n.t('nav.dashboard') }}</a>
          <a href="#users">{{ i18n.t('nav.users') }}</a>
          <a href="#organization">{{ i18n.t('nav.organization') }}</a>
          <a href="#email-queue">{{ i18n.t('nav.emailQueue') }}</a>
          <a href="#localization">{{ i18n.t('nav.localization') }}</a>
          <a href="#legal">{{ i18n.t('nav.legal') }}</a>
          @if (api.user()?.isPlatformAdmin) {
            <a routerLink="/platform">{{ i18n.t('nav.platform') }}</a>
          }
        </nav>
        <main class="content">
          <h1>{{ i18n.t('dashboard.summary') }}</h1>
          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }
          <section class="summary-grid" aria-label="summary">
            <article class="card">
              <h2>{{ i18n.t('dashboard.tenant') }}</h2>
              <p class="big">{{ usage()?.tenantCode ?? api.tenantId() ?? '—' }}</p>
              <p class="muted">{{ i18n.t('dashboard.plan') }}: {{ usage()?.plan ?? '—' }}</p>
            </article>
            <article class="card">
              <h2>{{ i18n.t('dashboard.currency') }} / {{ i18n.t('dashboard.timezone') }}</h2>
              <p class="big">{{ usage()?.currency ?? 'BDT' }}</p>
              <p class="muted">{{ usage()?.timeZone ?? 'Asia/Dhaka' }}</p>
            </article>
            <article class="card">
              <h2>{{ i18n.t('dashboard.language') }}</h2>
              <p class="big">{{ usage()?.defaultLanguage ?? 'bn-BD' }}</p>
              <p class="muted">{{ usage()?.supportedLanguages ?? 'bn-BD,en' }}</p>
            </article>
            <article class="card" id="localization">
              <h2>{{ i18n.t('dashboard.localizationComplete') }}</h2>
              <p class="big">
                {{
                  localizationComplete()
                    ? i18n.t('dashboard.localizationOk')
                    : i18n.t('dashboard.localizationIncomplete')
                }}
              </p>
            </article>
          </section>
          <section class="panel-grid">
            <article class="card" id="users">
              <h2>{{ i18n.t('nav.users') }}</h2>
              <p class="big">{{ users().length }}</p>
              @if (users().length === 0) {
                <p class="muted">{{ i18n.t('dashboard.noData') }}</p>
              }
            </article>
            <article class="card" id="organization">
              <h2>{{ i18n.t('dashboard.orgUnits') }}</h2>
              <p class="big">{{ orgUnits().length }}</p>
              @for (u of orgUnits().slice(0, 5); track u.id) {
                <p class="muted">{{ u.name }} ({{ u.code }})</p>
              }
            </article>
            <article class="card" id="email-queue">
              <h2>{{ i18n.t('dashboard.queue') }}</h2>
              <p class="big">{{ queue().length }}</p>
              @for (m of queue().slice(0, 5); track m.id) {
                <p class="muted">{{ m.subject }} — {{ m.status }}</p>
              }
            </article>
            <article class="card" id="legal">
              <h2>{{ i18n.t('dashboard.legalRules') }}</h2>
              <p class="big">{{ legalRules().length }}</p>
              @for (r of legalRules().slice(0, 5); track r.id) {
                <p class="muted">{{ r.name }} — {{ r.jurisdiction }}</p>
              }
            </article>
          </section>
          <p class="muted" id="tenant-memberships">
            {{ memberships().length }} {{ i18n.t('dashboard.memberships') }}
          </p>
          <p class="note">{{ i18n.t('app.subtitle') }}</p>
        </main>
      </div>
    </div>
  `,
})
export class DashboardComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly router = inject(Router);
  readonly usage = signal<UsageInfo | null>(null);
  readonly users = signal<Array<{ id: string; displayName: string; email: string }>>([]);
  readonly orgUnits = signal<Array<{ id: string; name: string; code: string }>>([]);
  readonly queue = signal<Array<{ id: string; subject: string; status: string }>>([]);
  readonly legalRules = signal<Array<{ id: string; name: string; jurisdiction: string }>>([]);
  readonly localizationComplete = signal(false);
  readonly memberships = signal<MembershipInfo[]>([]);
  readonly error = signal('');

  async ngOnInit(): Promise<void> {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.error.set('');
    try {
      const [usage, users, units, queue, legal, loc, memberships] = await Promise.all([
        this.api.get<UsageInfo>('/tenants/current/usage').catch(() => null),
        this.api
          .get<Array<{ id: string; displayName: string; email: string }>>('/users')
          .catch(() => []),
        this.api
          .get<Array<{ id: string; name: string; code: string }>>('/org/units')
          .catch(() => []),
        this.api
          .get<{ items: Array<{ id: string; subject: string; status: string }> }>('/email-queue')
          .catch(() => ({ items: [] })),
        this.api
          .get<Array<{ id: string; name: string; jurisdiction: string }>>('/legal/rule-sets')
          .catch(() => []),
        this.api
          .get<{ complete: boolean }>('/localization/check')
          .catch(() => ({ complete: false })),
        this.api.memberships().catch(() => []),
      ]);
      this.usage.set(usage);
      this.users.set(Array.isArray(users) ? users : []);
      this.orgUnits.set(Array.isArray(units) ? units : []);
      this.queue.set(queue.items ?? []);
      this.legalRules.set(Array.isArray(legal) ? legal : []);
      this.localizationComplete.set(!!loc.complete);
      this.memberships.set(memberships);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : 'error');
    }
  }

  async logout(): Promise<void> {
    this.api.logout();
    await this.router.navigateByUrl('/login');
  }
}

interface UsageInfo {
  tenantCode?: string;
  plan?: string;
  currency?: string;
  timeZone?: string;
  defaultLanguage?: string;
  supportedLanguages?: string;
}
