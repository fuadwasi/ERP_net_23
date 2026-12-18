import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TenantsService } from './proxy/api/tenants.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-platform-tenants',
  imports: [FormsModule, PagerComponent, RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformTenants') }}</h1>
        <div class="actions">
          <button type="button" (click)="openRegister()">Register tenant</button>
          <button type="button" class="secondary" (click)="openProvision()">
            Provision tenant
          </button>
          <button type="button" class="secondary" (click)="openAddDomain()">Add domain</button>
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
        </div>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }

      <section class="card">
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label
            >{{ i18n.t('common.search') }}
            <input
              name="tenantSearch"
              [(ngModel)]="search"
              [placeholder]="i18n.t('common.search')"
            />
          </label>
          <label
            >Page size
            <select
              name="tenantPageSize"
              [ngModel]="pageSize()"
              (ngModelChange)="changePageSize($event)"
            >
              <option [ngValue]="10">10</option>
              <option [ngValue]="20">20</option>
              <option [ngValue]="50">50</option>
            </select>
          </label>
          <div>
            <button type="submit">{{ i18n.t('common.search') }}</button>
          </div>
        </form>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>Tenant</th>
                <th>Status</th>
                <th>Plan</th>
                <th>Users / limit</th>
                <th>Locale / region</th>
                <th>Created</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (t of tenants(); track t.id) {
                <tr>
                  <td>
                    <div class="tenant-cell-main">{{ t.name }}</div>
                    <div class="tenant-cell-sub">{{ t.code }} · {{ t.legalName }}</div>
                  </td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-active]="t.status === 'Active'"
                      [class.status-suspended]="t.status === 'Suspended'"
                      [class.status-retired]="t.status === 'Retired'"
                      [class.status-pendingprovisioning]="t.status === 'PendingProvisioning'"
                      >{{ t.status }}</span
                    >
                  </td>
                  <td>{{ t.planCode }}</td>
                  <td>
                    <strong>{{ t.userCount ?? 0 }}</strong> / {{ t.maxUsers }}
                  </td>
                  <td>
                    <div>{{ t.defaultLanguage }} · {{ t.currency }}</div>
                    <div class="tenant-cell-sub">{{ t.timeZone }} · {{ t.country }}</div>
                  </td>
                  <td>{{ formatDate(t.createdAtUtc) }}</td>
                  <td class="actions">
                    <a [routerLink]="['/platform/tenants', t.id]"
                      ><button type="button" class="secondary">Details</button></a
                    >
                    <button type="button" class="secondary" (click)="openUsers(t)">
                      View users
                    </button>
                    @if (t.status === 'Active') {
                      <button
                        type="button"
                        class="secondary"
                        (click)="tenantAction(t.id, 'suspend')"
                      >
                        {{ i18n.t('common.suspend') }}
                      </button>
                    }
                    @if (t.status === 'Suspended' || t.status === 'Retired') {
                      <button
                        type="button"
                        class="secondary"
                        (click)="tenantAction(t.id, 'reactivate')"
                      >
                        {{ i18n.t('common.reactivate') }}
                      </button>
                    }
                    @if (t.status !== 'Retired') {
                      <button type="button" class="danger" (click)="tenantAction(t.id, 'retire')">
                        {{ i18n.t('common.retire') }}
                      </button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pager
          [page]="page()"
          [pageSize]="pageSize()"
          [totalCount]="totalCount()"
          (pageChange)="changePage($event)"
        />
      </section>

      @if (registerOpen()) {
        <div class="modal-backdrop" (click)="registerOpen.set(false)">
          <section
            class="modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="register-title"
            (click)="$event.stopPropagation()"
          >
            <div class="modal-header">
              <h2 id="register-title">Register tenant</h2>
              <button
                type="button"
                class="ghost"
                (click)="registerOpen.set(false)"
                aria-label="Close"
              >
                &times;
              </button>
            </div>
            <form (ngSubmit)="registerTenant()">
              <div class="form-grid">
                <label
                  >Code<input
                    name="registerCode"
                    [(ngModel)]="registerCode"
                    required
                    placeholder="e.g. ACME"
                /></label>
                <label>Name<input name="registerName" [(ngModel)]="registerName" required /></label>
                <label
                  >Legal name<input name="registerLegalName" [(ngModel)]="registerLegalName"
                /></label>
                <label
                  >Registration details<input name="registerDetails" [(ngModel)]="registerDetails"
                /></label>
              </div>
              <label
                >Initial domain (optional)
                <input
                  name="registerDomain"
                  [(ngModel)]="registerDomain"
                  [placeholder]="suggestedDomain()"
                />
              </label>
              <p class="form-hint">
                Domains are unique. Use a tenant-specific subdomain, for example
                {{ suggestedDomain() }}. The domain is stored explicitly per tenant.
              </p>
              <div class="modal-actions">
                <button type="button" class="secondary" (click)="registerOpen.set(false)">
                  {{ i18n.t('common.cancel') }}
                </button>
                <button type="submit">Register tenant</button>
              </div>
            </form>
          </section>
        </div>
      }

      @if (provisionOpen()) {
        <div class="modal-backdrop" (click)="provisionOpen.set(false)">
          <section
            class="modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="provision-title"
            (click)="$event.stopPropagation()"
          >
            <div class="modal-header">
              <h2 id="provision-title">Provision tenant</h2>
              <button
                type="button"
                class="ghost"
                (click)="provisionOpen.set(false)"
                aria-label="Close"
              >
                &times;
              </button>
            </div>
            <form (ngSubmit)="provisionTenant()">
              <div class="form-grid">
                <label
                  >Tenant
                  <select name="provisionTenantId" [(ngModel)]="selectedTenantId" required>
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (t of tenants(); track t.id) {
                      <option [value]="t.id">{{ t.code }} - {{ t.name }}</option>
                    }
                  </select>
                </label>
                <label
                  >Plan
                  <select name="provisionPlan" [(ngModel)]="provisionPlan" required>
                    @for (p of activePlans(); track p.id) {
                      <option [value]="p.code">{{ p.name }} (max {{ p.maxUsers }})</option>
                    }
                  </select>
                </label>
                <label
                  >Owner email<input
                    name="provisionOwnerEmail"
                    type="email"
                    [(ngModel)]="provisionOwnerEmail"
                    required
                /></label>
                <label
                  >Owner name<input name="provisionOwnerName" [(ngModel)]="provisionOwnerName"
                /></label>
                <label
                  >Legal category<input
                    name="provisionLegalCategory"
                    [(ngModel)]="provisionLegalCategory"
                /></label>
                <label
                  >Locale
                  <select name="provisionLocale" [(ngModel)]="provisionLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select>
                </label>
              </div>
              <p class="form-hint">
                Only active plans can provision new tenants. Deactivated plans remain assigned to
                existing tenants.
              </p>
              <div class="modal-actions">
                <button type="button" class="secondary" (click)="provisionOpen.set(false)">
                  {{ i18n.t('common.cancel') }}
                </button>
                <button type="submit">Provision tenant</button>
              </div>
            </form>
          </section>
        </div>
      }

      @if (domainOpen()) {
        <div class="modal-backdrop" (click)="domainOpen.set(false)">
          <section
            class="modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="domain-title"
            (click)="$event.stopPropagation()"
          >
            <div class="modal-header">
              <h2 id="domain-title">Add domain to tenant</h2>
              <button
                type="button"
                class="ghost"
                (click)="domainOpen.set(false)"
                aria-label="Close"
              >
                &times;
              </button>
            </div>
            <form (ngSubmit)="addDomain()">
              <div class="form-grid">
                <label
                  >Tenant
                  <select name="domainTenantId" [(ngModel)]="selectedTenantId" required>
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (t of tenants(); track t.id) {
                      <option [value]="t.id">{{ t.code }} - {{ t.name }}</option>
                    }
                  </select>
                </label>
                <label
                  >Domain<input
                    name="domainName"
                    [(ngModel)]="domainName"
                    required
                    placeholder="acme.erp.radiowavehub.com"
                /></label>
              </div>
              <p class="form-hint">
                Domain must be unique across tenants. Use a tenant-specific subdomain.
              </p>
              <div class="modal-actions">
                <button type="button" class="secondary" (click)="domainOpen.set(false)">
                  {{ i18n.t('common.cancel') }}
                </button>
                <button type="submit">Add domain</button>
              </div>
            </form>
          </section>
        </div>
      }

      @if (usersOpen()) {
        <div class="modal-backdrop" (click)="usersOpen.set(false)">
          <section
            class="modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="users-title"
            (click)="$event.stopPropagation()"
            style="width: min(980px, 100%)"
          >
            <div class="modal-header">
              <h2 id="users-title">
                Tenant users — {{ usersTenant()?.name }} ({{ usersTenant()?.code }})
              </h2>
              <button type="button" class="ghost" (click)="usersOpen.set(false)" aria-label="Close">
                &times;
              </button>
            </div>
            @if (usage(); as u) {
              <div class="kpi-grid">
                <article class="kpi">
                  <div class="kpi-label">Plan</div>
                  <div class="kpi-value" style="font-size:1.1rem">{{ u.planCode }}</div>
                </article>
                <article class="kpi">
                  <div class="kpi-label">Current users</div>
                  <div class="kpi-value">{{ u.currentUsers }}</div>
                </article>
                <article class="kpi">
                  <div class="kpi-label">Max users</div>
                  <div class="kpi-value">{{ u.maxUsers }}</div>
                </article>
                <article class="kpi">
                  <div class="kpi-label">Status</div>
                  <div class="kpi-value" style="font-size:1rem">
                    {{ u.tenantCode }} · {{ usersTenant()?.status }}
                  </div>
                </article>
              </div>
            }
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Email</th>
                    <th>Name</th>
                    <th>Phone</th>
                    <th>Employee ID</th>
                    <th>User status</th>
                    <th>Membership</th>
                    <th>MFA</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (user of tenantUsers(); track user.id) {
                    <tr>
                      <td>{{ user.email }}</td>
                      <td>{{ user.displayName }}</td>
                      <td>{{ user.phoneNumber || '-' }}</td>
                      <td>{{ user.employeeId || '-' }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="user.userStatus === 'Active'"
                          [class.status-suspended]="user.userStatus === 'Suspended'"
                          [class.status-disabled]="user.userStatus === 'Disabled'"
                          [class.status-retired]="user.userStatus === 'Terminated'"
                          >{{ user.userStatus }}</span
                        >
                      </td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="user.membershipStatus === 'Active'"
                          [class.status-suspended]="user.membershipStatus === 'Suspended'"
                          [class.status-disabled]="user.membershipStatus === 'Disabled'"
                          >{{ user.membershipStatus }}</span
                        >
                      </td>
                      <td>{{ user.mfaEnabled ? 'Enabled' : 'Disabled' }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editModalUser(user)">
                          Edit
                        </button>
                        <button type="button" class="secondary" (click)="toggleModalMfa(user)">
                          {{ user.mfaEnabled ? 'Disable MFA' : 'Enable MFA' }}
                        </button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="8" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <div class="actions" style="justify-content: space-between; margin-top: 0.5rem">
              <div class="actions">
                <button
                  type="button"
                  class="secondary"
                  [disabled]="usersPage() <= 1"
                  (click)="changeUsersPage(usersPage() - 1)"
                >
                  Previous
                </button>
                <span class="muted">Page {{ usersPage() }}</span>
                <button
                  type="button"
                  class="secondary"
                  [disabled]="usersPage() * 20 >= usersTotal()"
                  (click)="changeUsersPage(usersPage() + 1)"
                >
                  Next
                </button>
              </div>
              @if (tenantDomains().length) {
                <div class="muted">Domains: {{ domainsText() }}</div>
              }
            </div>
            @if (editingUserId()) {
              <div class="card" style="background: var(--erp-surface-alt); margin-top: .75rem">
                <h3>Edit user ? {{ euEmail }}</h3>
                <form (ngSubmit)="saveModalUser()" class="form-grid">
                  <label
                    >Display name<input name="modalEuName" [(ngModel)]="euName" required
                  /></label>
                  <label
                    >Email<input name="modalEuEmail" type="email" [(ngModel)]="euEmail" required
                  /></label>
                  <label
                    >Phone<input name="modalEuPhone" type="tel" [(ngModel)]="euPhone" required
                  /></label>
                  <label
                    >Employee ID<input name="modalEuEmployee" [(ngModel)]="euEmployee"
                  /></label>
                  <label>Preferred language<input name="modalEuLang" [(ngModel)]="euLang" /></label>
                  <div class="actions">
                    <button type="submit">Save user</button>
                    <button type="button" class="secondary" (click)="editingUserId.set(null)">
                      Cancel
                    </button>
                  </div>
                </form>
                <form (ngSubmit)="resetModalPassword()" class="form-grid">
                  <label
                    >New password (reset)<input
                      name="modalEuPassword"
                      type="password"
                      [(ngModel)]="euPassword"
                      required
                  /></label>
                  <div><button type="submit" class="secondary">Reset password</button></div>
                </form>
              </div>
            }
          </section>
        </div>
      }
    </div>
  `,
})
export class PlatformTenantsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly tenantsProxy = inject(TenantsService);
  private readonly platformAdmin = inject(PlatformAdminService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly tenants = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly totalCount = signal(0);
  readonly registerOpen = signal(false);
  readonly provisionOpen = signal(false);
  readonly domainOpen = signal(false);
  readonly usersOpen = signal(false);
  readonly plans = signal<any[]>([]);
  readonly tenantUsers = signal<any[]>([]);
  readonly usersTotal = signal(0);
  readonly usersPage = signal(1);
  readonly usage = signal<any>(null);
  readonly tenantDomains = signal<any[]>([]);
  readonly usersTenant = signal<any>(null);
  readonly editingUserId = signal<string | null>(null);
  euName = '';
  euEmail = '';
  euPhone = '';
  euEmployee = '';
  euLang = 'en';
  euPassword = '';
  search = '';
  selectedTenantId = '';
  registerCode = '';
  registerName = '';
  registerLegalName = '';
  registerDetails = '';
  registerDomain = '';
  provisionPlan = '';
  provisionOwnerEmail = '';
  provisionOwnerName = '';
  provisionLegalCategory = '';
  provisionLocale = 'en';
  domainName = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(
        this.tenantsProxy.getPlatformTenants(
          this.page(),
          this.pageSize(),
          this.search || undefined,
        ),
      );
      if (Array.isArray(result)) {
        this.tenants.set(result);
        this.totalCount.set(result.length);
      } else {
        this.tenants.set(result?.items ?? []);
        this.totalCount.set(Number(result?.totalCount ?? 0));
        this.page.set(Number(result?.page ?? this.page()));
        this.pageSize.set(Number(result?.pageSize ?? this.pageSize()));
      }
      if (!this.selectedTenantId && this.tenants().length)
        this.selectedTenantId = this.tenants()[0].id;
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  applySearch(): void {
    this.page.set(1);
    void this.load();
  }

  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }

  changePageSize(size: number): void {
    this.pageSize.set(Number(size) || 20);
    this.page.set(1);
    void this.load();
  }

  formatDate(value: string | undefined): string {
    if (!value) return '-';
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? value : d.toISOString().slice(0, 10);
  }

  suggestedDomain(): string {
    const code = (this.registerCode || 'tenant')
      .trim()
      .toLowerCase()
      .replace(/[^a-z0-9-]/g, '-');
    return `${code || 'tenant'}.erp.radiowavehub.com`;
  }

  activePlans(): any[] {
    return this.plans().filter((p) => p.isActive);
  }

  domainsText(): string {
    return this.tenantDomains()
      .map((d) => d.domain)
      .join(', ');
  }

  openRegister(): void {
    this.registerCode = '';
    this.registerName = '';
    this.registerLegalName = '';
    this.registerDetails = '';
    this.registerDomain = '';
    this.registerOpen.set(true);
  }

  async openProvision(): Promise<void> {
    this.error.set('');
    try {
      const plans: any = await firstValueFrom(this.tenantsProxy.getPlatformPlans());
      this.plans.set(Array.isArray(plans) ? plans : []);
      if (!this.provisionPlan || !this.activePlans().some((p) => p.code === this.provisionPlan)) {
        this.provisionPlan = this.activePlans()[0]?.code ?? '';
      }
      this.provisionOpen.set(true);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  openAddDomain(): void {
    this.domainName = '';
    this.domainOpen.set(true);
  }

  async openUsers(tenant: any): Promise<void> {
    this.usersTenant.set(tenant);
    this.selectedTenantId = tenant.id;
    this.usersPage.set(1);
    this.editingUserId.set(null);
    this.usersOpen.set(true);
    this.error.set('');
    try {
      const [usage, domains, users] = await Promise.all([
        firstValueFrom(this.tenantsProxy.getPlatformTenantsByIdUsage(tenant.id)),
        firstValueFrom(this.tenantsProxy.getPlatformTenantsByIdDomains(tenant.id)),
        firstValueFrom(this.tenantsProxy.getPlatformTenantsByIdUsers(tenant.id, 1, 20)),
      ]);
      this.usage.set(usage);
      this.tenantDomains.set(Array.isArray(domains) ? domains : []);
      this.applyUsersResult(users);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async changeUsersPage(page: number): Promise<void> {
    const tenant = this.usersTenant();
    if (!tenant) return;
    this.usersPage.set(Math.max(1, page));
    try {
      const users = await firstValueFrom(
        this.tenantsProxy.getPlatformTenantsByIdUsers(tenant.id, this.usersPage(), 20),
      );
      this.applyUsersResult(users);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  private applyUsersResult(result: any): void {
    if (Array.isArray(result)) {
      this.tenantUsers.set(result);
      this.usersTotal.set(result.length);
    } else {
      this.tenantUsers.set(result?.items ?? []);
      this.usersTotal.set(Number(result?.totalCount ?? 0));
    }
  }

  editModalUser(user: any): void {
    this.editingUserId.set(user.id);
    this.euName = user.displayName || '';
    this.euEmail = user.email || '';
    this.euPhone = user.phoneNumber || '';
    this.euEmployee = user.employeeId || '';
    this.euLang = user.preferredLanguage || 'en';
    this.euPassword = '';
  }

  private async reloadModalUsers(): Promise<void> {
    const tenant = this.usersTenant();
    if (!tenant) return;
    const users = await firstValueFrom(
      this.tenantsProxy.getPlatformTenantsByIdUsers(tenant.id, this.usersPage(), 20),
    );
    this.applyUsersResult(users);
  }

  async saveModalUser(): Promise<void> {
    const id = this.editingUserId();
    const tenant = this.usersTenant();
    if (!id || !tenant) return;
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.platformAdmin.updatePlatformUser(id, {
          tenantId: tenant.id,
          displayName: this.euName,
          email: this.euEmail,
          phoneNumber: this.euPhone,
          employeeId: this.euEmployee || null,
          preferredLanguage: this.euLang,
          status: null,
        }),
      );
      this.message.set(`User ${this.euEmail} updated`);
      this.editingUserId.set(null);
      await this.reloadModalUsers();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async resetModalPassword(): Promise<void> {
    const id = this.editingUserId();
    const tenant = this.usersTenant();
    if (!id || !tenant) return;
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.platformAdmin.resetPlatformUserPassword(id, {
          tenantId: tenant.id,
          newPassword: this.euPassword,
        }),
      );
      this.message.set(`Password reset for ${this.euEmail}`);
      this.euPassword = '';
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async toggleModalMfa(user: any): Promise<void> {
    const tenant = this.usersTenant();
    if (!tenant) return;
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.platformAdmin.setPlatformUserMfa(user.id, {
          tenantId: tenant.id,
          enabled: !user.mfaEnabled,
        }),
      );
      this.message.set(`MFA ${!user.mfaEnabled ? 'enabled' : 'disabled'} for ${user.email}`);
      await this.reloadModalUsers();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    this.loading.set(true);
    try {
      await action();
      this.message.set(success);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  async registerTenant(): Promise<void> {
    await this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenants({
            code: this.registerCode,
            name: this.registerName,
            legalName: this.registerLegalName || this.registerName,
            registrationDetails: this.registerDetails || null,
            domain: this.registerDomain || null,
          }),
        ),
      'Tenant registered',
    );
    if (!this.error()) this.registerOpen.set(false);
  }

  async provisionTenant(): Promise<void> {
    await this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenantsByIdProvision(this.selectedTenantId, {
            planCode: this.provisionPlan,
            ownerEmail: this.provisionOwnerEmail,
            ownerName: this.provisionOwnerName || this.provisionOwnerEmail,
            legalCategory: this.provisionLegalCategory || null,
            locale: this.provisionLocale,
          }),
        ),
      'Tenant provisioned',
    );
    if (!this.error()) this.provisionOpen.set(false);
  }

  async addDomain(): Promise<void> {
    await this.run(
      () =>
        firstValueFrom(
          this.tenantsProxy.postTenantsByIdDomains(this.selectedTenantId, {
            domain: this.domainName,
          }),
        ),
      'Domain added',
    );
    if (!this.error()) this.domainOpen.set(false);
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
}
