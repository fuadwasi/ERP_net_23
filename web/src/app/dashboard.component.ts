import { Component, OnInit, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService, MembershipInfo } from './api.service';
import { I18nService } from './i18n.service';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';
import { CommunicationService } from './proxy/api/communication.service';
import { LegalService } from './proxy/api/legal.service';
import { LocalizationService } from './proxy/api/localization.service';
import { OrganizationService } from './proxy/api/organization.service';
import { TenantsService } from './proxy/api/tenants.service';
import { UsersService } from './proxy/api/users.service';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <div class="page-content">
      <h1>{{ i18n.t('dashboard.summary') }}</h1>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      <section class="summary-grid" aria-label="summary">
        <a class="card card-link" routerLink="/company-profile">
          <h2>{{ i18n.t('dashboard.tenant') }}</h2>
          <p class="big">{{ usage()?.tenantCode ?? api.tenantId() ?? '-' }}</p>
          <p class="muted">{{ i18n.t('dashboard.plan') }}: {{ usage()?.plan ?? '-' }}</p>
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" routerLink="/configuration">
          <h2>{{ i18n.t('dashboard.currency') }} / {{ i18n.t('dashboard.timezone') }}</h2>
          <p class="big">{{ formattedCurrency() }} ({{ usage()?.currency ?? 'BDT' }})</p>
          <p class="muted">{{ usage()?.timeZone ?? 'Asia/Dhaka' }}</p>
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" routerLink="/localization">
          <h2>{{ i18n.t('dashboard.language') }}</h2>
          <p class="big">{{ usage()?.defaultLanguage ?? 'bn-BD' }}</p>
          <p class="muted">{{ usage()?.supportedLanguages ?? 'bn-BD,en' }}</p>
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" id="localization" routerLink="/localization">
          <h2>{{ i18n.t('dashboard.localizationComplete') }}</h2>
          <p class="big">
            {{
              localizationComplete()
                ? i18n.t('dashboard.localizationOk')
                : i18n.t('dashboard.localizationIncomplete')
            }}
          </p>
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
      </section>
      <section class="panel-grid">
        <a class="card card-link" id="users" routerLink="/users">
          <h2>{{ i18n.t('nav.users') }}</h2>
          <p class="big">{{ userCount() }}</p>
          @if (userCount() === 0) {
            <p class="muted">{{ i18n.t('dashboard.noData') }}</p>
          }
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" id="organization" routerLink="/organization">
          <h2>{{ i18n.t('dashboard.orgUnits') }}</h2>
          <p class="big">{{ orgUnits().length }}</p>
          @for (u of orgUnits().slice(0, 5); track u.id) {
            <p class="muted">{{ u.name }} ({{ u.code }})</p>
          }
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" id="email-queue" routerLink="/email-queue">
          <h2>{{ i18n.t('dashboard.queue') }}</h2>
          <p class="big">{{ queue().length }}</p>
          @for (m of queue().slice(0, 5); track m.id) {
            <p class="muted">{{ m.subject }} - {{ m.status }}</p>
          }
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
        <a class="card card-link" id="legal" routerLink="/legal">
          <h2>{{ i18n.t('dashboard.legalRules') }}</h2>
          <p class="big">{{ legalRules().length }}</p>
          @for (r of legalRules().slice(0, 5); track r.id) {
            <p class="muted">{{ r.name }} - {{ r.jurisdiction }}</p>
          }
          <span class="card-link-hint">{{ i18n.t('dashboard.viewAll') }} &rarr;</span>
        </a>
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
  private readonly authProxy = inject(AbpAuthService);
  private readonly communicationProxy = inject(CommunicationService);
  private readonly legalProxy = inject(LegalService);
  private readonly localizationProxy = inject(LocalizationService);
  private readonly organizationProxy = inject(OrganizationService);
  private readonly tenantsProxy = inject(TenantsService);
  private readonly usersProxy = inject(UsersService);
  readonly usage = signal<UsageInfo | null>(null);
  readonly users = signal<Array<{ id: string; displayName: string; email: string }>>([]);
  readonly userCount = signal(0);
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
        const memberships = await firstValueFrom(this.authProxy.getAuthMemberships()).catch(
          () => [],
        );
        this.usage.set(null);
        this.users.set([]);
        this.userCount.set(0);
        this.orgUnits.set([]);
        this.queue.set([]);
        this.legalRules.set([]);
        this.localizationComplete.set(false);
        this.memberships.set(memberships as MembershipInfo[]);
        return;
      }
      const [usage, users, units, queue, legal, loc, memberships] = await Promise.all([
        firstValueFrom(this.tenantsProxy.getTenantsCurrentUsage()).catch(() => null),
        firstValueFrom(this.usersProxy.getUsers(1, 5)).catch(() => ({ items: [], totalCount: 0 })),
        firstValueFrom(this.organizationProxy.getOrgUnits()).catch(() => []),
        firstValueFrom(this.communicationProxy.getEmailQueue(undefined, 1, 20)).catch(() => ({
          items: [],
        })),
        firstValueFrom(this.legalProxy.getLegalRuleSets()).catch(() => []),
        firstValueFrom(this.localizationProxy.getLocalizationCheck()).catch(() => ({
          complete: false,
        })),
        firstValueFrom(this.authProxy.getAuthMemberships()).catch(() => []),
      ]);
      this.usage.set(usage as UsageInfo | null);
      if (Array.isArray(users)) {
        this.users.set(users);
        this.userCount.set(users.length);
      } else {
        this.users.set(users?.items ?? []);
        this.userCount.set(Number(users?.totalCount ?? users?.items?.length ?? 0));
      }
      this.orgUnits.set(Array.isArray(units) ? units : []);
      this.queue.set(queue?.items ?? []);
      this.legalRules.set(Array.isArray(legal) ? legal : []);
      this.localizationComplete.set(!!loc?.complete);
      this.memberships.set(Array.isArray(memberships) ? (memberships as MembershipInfo[]) : []);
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
