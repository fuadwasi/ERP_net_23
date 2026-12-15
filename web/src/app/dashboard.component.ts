import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-dashboard',
  template: `
    <div class="page-content">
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
          <p class="big">{{ formattedCurrency() }} ({{ usage()?.currency ?? 'BDT' }})</p>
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
      <p class="muted" id="local-time">
        {{ i18n.t('dashboard.localTime') }}: {{ formattedLocalTime() }}
      </p>
      <p class="muted" id="currency-format">
        {{ formattedCurrency() }} — {{ formatNumber(125000.5) }} {{ usage()?.currency ?? 'BDT' }}
      </p>
      <p class="note">{{ i18n.t('app.subtitle') }}</p>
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
      if (this.api.user()?.isPlatformAdmin && !this.api.tenantId()) {
        const memberships = await this.api.memberships().catch(() => []);
        this.usage.set(null);
        this.users.set([]);
        this.orgUnits.set([]);
        this.queue.set([]);
        this.legalRules.set([]);
        this.localizationComplete.set(false);
        this.memberships.set(memberships);
        return;
      }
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
      this.queue.set(queue?.items ?? []);
      this.legalRules.set(Array.isArray(legal) ? legal : []);
      this.localizationComplete.set(!!loc?.complete);
      this.memberships.set(memberships);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : 'error');
    }
  }

  async logout(): Promise<void> {
    await this.api.logout();
    await this.router.navigateByUrl('/login');
  }

  formattedLocalTime(): string {
    const locale = this.i18n.locale();
    const formatter = new Intl.DateTimeFormat(locale === 'bn-BD' ? 'bn-BD' : 'en-GB', {
      timeZone: 'Asia/Dhaka',
      dateStyle: 'medium',
      timeStyle: 'medium',
    });
    return formatter.format(new Date());
  }

  formatNumber(value: number): string {
    const locale = this.i18n.locale();
    return new Intl.NumberFormat(locale === 'bn-BD' ? 'bn-BD' : 'en-US', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(value);
  }

  formattedCurrency(): string {
    const locale = this.i18n.locale();
    const currency = this.usage()?.currency ?? 'BDT';
    const symbol = currency === 'BDT' ? '৳' : currency;
    return `${symbol} ${currency}`;
  }
}

interface UsageInfo {
  tenantCode?: string;
  plan?: string;
  currency?: string;
  timeZone?: string;
  defaultLanguage?: string;
  supportedLanguages?: string;
  maxUsers?: number;
}
