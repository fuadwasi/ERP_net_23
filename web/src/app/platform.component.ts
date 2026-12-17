import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { ConfigurationService } from './proxy/api/configuration.service';
import { ModulesService } from './proxy/api/modules.service';
import { SupportAccessService } from './proxy/api/support-access.service';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="app-shell">
      <header class="app-header">
        <div>
          <strong>{{ i18n.t('app.title') }}</strong>
          <span class="muted"> · {{ i18n.t('nav.platform') }} · {{ api.user()?.displayName }}</span>
        </div>
        <div class="header-actions">
          <button type="button" class="secondary" (click)="i18n.toggle()">{{ i18n.t('common.languageSwitch') }}</button>
          <button type="button" class="secondary" (click)="refresh()">{{ i18n.t('dashboard.refresh') }}</button>
          <button type="button" class="secondary" (click)="logout()">{{ i18n.t('auth.signOut') }}</button>
        </div>
      </header>
      <div class="layout">
        <nav class="sidebar" aria-label="Platform">
          <a routerLink="/platform" fragment="dashboard" routerLinkActive="active">{{ i18n.t('nav.platformDashboard') }}</a>
          <a routerLink="/platform" fragment="tenants">{{ i18n.t('nav.platformTenants') }}</a>
          <a routerLink="/platform" fragment="plans">{{ i18n.t('nav.platformPlans') }}</a>
          <a routerLink="/platform" fragment="config">{{ i18n.t('nav.platformConfig') }}</a>
          <a routerLink="/platform" fragment="support">{{ i18n.t('nav.platformSupport') }}</a>
          <a routerLink="/platform" fragment="monitoring">{{ i18n.t('nav.platformMonitoring') }}</a>
          <a routerLink="/platform" fragment="audit">{{ i18n.t('nav.platformAudit') }}</a>
          <a routerLink="/platform" fragment="modules">{{ i18n.t('nav.platformModules') }}</a>
          @if (api.tenantId()) {
            <a routerLink="/dashboard">{{ i18n.t('nav.backToTenant') }}</a>
          }
        </nav>
        <main class="content">
          <h1>{{ i18n.t('nav.platform') }}</h1>
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          @if (message()) { <p class="success" role="status">{{ message() }}</p> }
          @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }

          <section class="card" id="dashboard">
            <h2>{{ i18n.t('nav.platformDashboard') }}</h2>
            <p class="muted">{{ i18n.t('dashboard.platformOnly') }}</p>
            <button type="button" class="secondary" (click)="refresh()">Refresh platform data</button>
          </section>

          <section class="card" id="tenants">
            <h2>{{ i18n.t('nav.platformTenants') }}</h2>
            <form (ngSubmit)="registerTenant()">
              <div class="form-grid">
                <label>Code<input name="registerCode" [(ngModel)]="registerCode" required /></label>
                <label>Name<input name="registerName" [(ngModel)]="registerName" required /></label>
                <label>Legal name<input name="registerLegalName" [(ngModel)]="registerLegalName" /></label>
                <label>Domain<input name="registerDomain" [(ngModel)]="registerDomain" /></label>
              </div>
              <button type="submit">Register tenant</button>
            </form>
            <form (ngSubmit)="provisionTenant()">
              <div class="form-grid">
                <label>Tenant ID<select name="provisionTenantId" [(ngModel)]="selectedTenantId"><option value="">—</option>@for (t of tenants(); track t.id) { <option [value]="t.id">{{ t.code }} - {{ t.name }}</option> }</select></label>
                <label>Plan<select name="provisionPlan" [(ngModel)]="provisionPlan"><option>Standard</option><option>Enterprise</option></select></label>
                <label>Owner email<input name="provisionOwnerEmail" type="email" [(ngModel)]="provisionOwnerEmail" /></label>
                <label>Legal category<input name="provisionLegalCategory" [(ngModel)]="provisionLegalCategory" /></label>
              </div>
              <button type="submit">Provision tenant</button>
            </form>
            <form (ngSubmit)="addDomain()">
              <div class="form-grid">
                <label>Tenant<select name="domainTenantId" [(ngModel)]="selectedTenantId"><option value="">—</option>@for (t of tenants(); track t.id) { <option [value]="t.id">{{ t.code }}</option> }</select></label>
                <label>Domain<input name="domainName" [(ngModel)]="domainName" /></label>
              </div>
              <button type="submit">Add domain</button>
            </form>
            <table>
              <thead><tr><th>Code</th><th>Name</th><th>Status</th><th>Country</th><th>Currency</th><th>Timezone</th><th>Plan</th><th>Max users</th><th>{{ i18n.t('common.actions') }}</th></tr></thead>
              <tbody>
                @for (t of tenants(); track t.id) {
                  <tr>
                    <td>{{ t.code }}</td><td>{{ t.name }}</td><td>{{ t.status }}</td><td>{{ t.country }}</td><td>{{ t.currency }}</td><td>{{ t.timeZone }}</td><td>{{ t.planCode }}</td><td>{{ t.maxUsers }}</td>
                    <td class="actions">
                      <button type="button" class="secondary" (click)="selectTenant(t.id)">Usage</button>
                      <button type="button" class="secondary" (click)="tenantAction(t.id, 'suspend')">Suspend</button>
                      <button type="button" class="secondary" (click)="tenantAction(t.id, 'reactivate')">Reactivate</button>
                      <button type="button" class="secondary" (click)="tenantAction(t.id, 'retire')">Retire</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
            @if (usage()) {
              <pre class="code-block">{{ usage() }}</pre>
            }
          </section>

          <section class="card" id="plans">
            <h2>{{ i18n.t('nav.platformPlans') }}</h2>
            <p class="muted">Plans visible via tenant registry: Standard (max 100 users), Enterprise (max 10,000 users).</p>
            <table>
              <thead><tr><th>Tenant</th><th>Plan</th><th>Max users</th><th>Status</th></tr></thead>
              <tbody>@for (t of tenants(); track t.id) { <tr><td>{{ t.code }}</td><td>{{ t.planCode }}</td><td>{{ t.maxUsers }}</td><td>{{ t.status }}</td></tr> }</tbody>
            </table>
          </section>

          <section class="card" id="config">
            <h2>{{ i18n.t('nav.platformConfig') }}</h2>
            <p class="muted">Global configuration is managed through platform configuration definitions and environment-backed security settings.</p>
            <form (ngSubmit)="savePlatformConfig()">
              <div class="form-grid">
                <label>Config key<input name="platformConfigKey" [(ngModel)]="platformConfigKey" /></label>
                <label>Value<input name="platformConfigValue" [(ngModel)]="platformConfigValue" /></label>
              </div>
              <button type="submit">Save global config</button>
            </form>
          </section>

          <section class="card" id="support">
            <h2>{{ i18n.t('nav.platformSupport') }}</h2>
            <form (ngSubmit)="requestSupportGrant()">
              <div class="form-grid">
                <label>Tenant ID<input name="grantTenantId" [(ngModel)]="grantTenantId" /></label>
                <label>Support engineer user ID<input name="grantEngineerId" [(ngModel)]="grantEngineerId" /></label>
                <label>Purpose<input name="grantPurpose" [(ngModel)]="grantPurpose" /></label>
                <label>Scope permissions (csv)<input name="grantScopes" [(ngModel)]="grantScopes" /></label>
              </div>
              <button type="submit">Request support grant</button>
            </form>
          </section>

          <section class="card" id="monitoring">
            <h2>{{ i18n.t('nav.platformMonitoring') }}</h2>
            <p><button type="button" class="secondary" (click)="loadMonitoring()">Refresh health & metrics</button></p>
            <pre class="code-block">{{ monitoring() }}</pre>
          </section>

          <section class="card" id="audit">
            <h2>{{ i18n.t('nav.platformAudit') }}</h2>
            <table>
              <thead><tr><th>#</th><th>Action</th><th>Resource</th><th>Outcome</th><th>Time (UTC)</th></tr></thead>
              <tbody>@for (a of audit(); track a.id) { <tr><td>{{ a.sequenceNumber }}</td><td>{{ a.action }}</td><td>{{ a.resourceType }}</td><td>{{ a.outcome }}</td><td>{{ a.occurredAtUtc }}</td></tr> }</tbody>
            </table>
          </section>

          <section class="card" id="modules">
            <h2>{{ i18n.t('nav.platformModules') }}</h2>
            <table>
              <thead><tr><th>Module</th><th>Name</th><th>Version</th><th>Core compatibility</th></tr></thead>
              <tbody>@for (m of modules(); track m.moduleId) { <tr><td>{{ m.moduleId }}</td><td>{{ m.displayName }}</td><td>{{ m.version }}</td><td>{{ m.coreCompatibilityRange }}</td></tr> }</tbody>
            </table>
          </section>
        </main>
      </div>
    </div>
  `,
})
export class PlatformComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly configurationProxy = inject(ConfigurationService);
  private readonly modulesProxy = inject(ModulesService);
  private readonly supportAccessProxy = inject(SupportAccessService);
  private readonly tenantsProxy = inject(TenantsService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly tenants = signal<any[]>([]);
  readonly audit = signal<any[]>([]);
  readonly modules = signal<any[]>([]);
  readonly monitoring = signal('');
  readonly usage = signal('');
  selectedTenantId = '';
  registerCode = ''; registerName = ''; registerLegalName = ''; registerDomain = '';
  provisionPlan = 'Standard'; provisionOwnerEmail = ''; provisionLegalCategory = '';
  domainName = '';
  platformConfigKey = 'Pagination:DefaultPageSize'; platformConfigValue = '20';
  grantTenantId = ''; grantEngineerId = ''; grantPurpose = ''; grantScopes = 'users.read';

  async ngOnInit(): Promise<void> {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true); this.error.set('');
    try {
      const [tenants, audit, modules, health, metrics] = await Promise.all([
        firstValueFrom(this.tenantsProxy.getPlatformTenants()),
        firstValueFrom(this.tenantsProxy.getPlatformAudit(100)).catch(() => []),
        firstValueFrom(this.modulesProxy.getModules()).catch(() => []),
        this.api.getRoot<any>('/health/ready').catch(() => null),
        this.api.getRoot<any>('/metrics').catch(() => null),
      ]);
      this.tenants.set(tenants || []);
      this.audit.set(audit || []);
      this.modules.set(modules || []);
      this.monitoring.set(JSON.stringify({ health, metrics }, null, 2));
      if (!this.selectedTenantId && tenants?.length) this.selectedTenantId = tenants[0].id;
    } catch (e) { this.error.set(e instanceof Error ? e.message : String(e)); }
    finally { this.loading.set(false); }
  }

  private async run(action: () => Promise<unknown>, success = 'Done'): Promise<void> {
    this.error.set(''); this.message.set(''); this.loading.set(true);
    try { await action(); this.message.set(success); await this.refresh(); }
    catch (e) { this.error.set(e instanceof Error ? e.message : String(e)); }
    finally { this.loading.set(false); }
  }

  registerTenant(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenants({
            code: this.registerCode,
            name: this.registerName,
            legalName: this.registerLegalName || this.registerName,
            domain: this.registerDomain || null,
          }),
        ),
      'Tenant registered',
    );
  }
  provisionTenant(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenantsByIdProvision(this.selectedTenantId, {
            planCode: this.provisionPlan,
            ownerEmail: this.provisionOwnerEmail,
            legalCategory: this.provisionLegalCategory || null,
          }),
        ),
      'Tenant provisioned',
    );
  }
  addDomain(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenantsByIdDomains(this.selectedTenantId, {
            domain: this.domainName,
          }),
        ),
      'Domain added',
    );
  }
  tenantAction(id: string, action: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          action === 'suspend'
            ? this.tenantsProxy.postTenantsByIdSuspend(id)
            : action === 'reactivate'
              ? this.tenantsProxy.postTenantsByIdReactivate(id)
              : this.tenantsProxy.postTenantsByIdRetire(id),
        ),
      `Tenant ${action} done`,
    );
  }
  async selectTenant(id: string): Promise<void> {
    this.selectedTenantId = id;
    try {
      this.usage.set(
        JSON.stringify(await firstValueFrom(this.tenantsProxy.getPlatformTenantsByIdUsage(id)), null, 2),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
  savePlatformConfig(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.configurationProxy.putConfigValues({
            key: this.platformConfigKey,
            scope: 'Platform',
            scopeReference: '',
            value: this.platformConfigValue,
          }),
        ),
      'Global configuration saved',
    );
  }
  requestSupportGrant(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.supportAccessProxy.postPlatformSupportAccessGrants({
            tenantId: this.grantTenantId || this.selectedTenantId,
            supportEngineerUserId: this.grantEngineerId || this.api.user()?.id,
            purpose: this.grantPurpose,
            scopePermissions: this.grantScopes
              .split(',')
              .map((x) => x.trim())
              .filter(Boolean),
          }),
        ),
      'Support access grant requested',
    );
  }
  async loadMonitoring(): Promise<void> {
    try { const [health, metrics] = await Promise.all([this.api.getRoot('/health/ready'), this.api.getRoot('/metrics')]); this.monitoring.set(JSON.stringify({ health, metrics }, null, 2)); }
    catch (e) { this.error.set(e instanceof Error ? e.message : String(e)); }
  }
  async logout(): Promise<void> { await this.api.logout(); await this.router.navigateByUrl('/login'); }
}
