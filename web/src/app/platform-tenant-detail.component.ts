import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-tenant-detail',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>Tenant details — {{ tenant()?.name || '...' }}</h1>
        <div class="actions">
          <a routerLink="/platform/tenants"
            ><button type="button" class="secondary">Back to tenants</button></a
          >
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
      @if (tenant(); as t) {
        <div class="kpi-grid">
          <article class="kpi">
            <div class="kpi-label">Code</div>
            <div class="kpi-value" style="font-size:1.1rem">{{ t.code }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Status</div>
            <div class="kpi-value">
              <span
                class="status-badge"
                [class.status-active]="t.status === 'Active'"
                [class.status-suspended]="t.status === 'Suspended'"
                [class.status-retired]="t.status === 'Retired'"
                >{{ t.status }}</span
              >
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Plan</div>
            <div class="kpi-value" style="font-size:1.1rem">{{ t.planCode }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Users</div>
            <div class="kpi-value">{{ t.userCount }} / {{ t.maxUsers }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Currency / Time zone</div>
            <div class="kpi-value" style="font-size:1rem">{{ t.currency }} · {{ t.timeZone }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Default language</div>
            <div class="kpi-value" style="font-size:1.1rem">
              {{ t.defaultLanguage }} ({{ t.supportedLanguages }})
            </div>
          </article>
        </div>
        <section class="card">
          <h2>Company information</h2>
          <div class="form-grid">
            <div><strong>Legal name:</strong> {{ t.legalName }}</div>
            <div><strong>Country:</strong> {{ t.country }}</div>
            <div><strong>Registration details:</strong> {{ t.registrationDetails || '-' }}</div>
            <div><strong>Created:</strong> {{ t.createdAtUtc }}</div>
          </div>
        </section>
      }

      <section class="card">
        <h2>Domains</h2>
        <form (ngSubmit)="addDomain()" class="form-grid">
          <label
            >New domain<input
              name="newDomain"
              [(ngModel)]="newDomain"
              placeholder="tenant.erp.radiowavehub.com"
              required
          /></label>
          <div><button type="submit">Add domain</button></div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Domain</th>
                <th>Created</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (d of domains(); track d.id) {
                <tr>
                  <td>{{ d.domain }}</td>
                  <td>{{ d.createdAtUtc }}</td>
                  <td>
                    <button type="button" class="danger" (click)="removeDomain(d)">Remove</button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="3" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>Addresses</h2>
        <form (ngSubmit)="saveAddress()" class="form-grid">
          <label>Label<input name="addrLabel" [(ngModel)]="addrLabel" /></label>
          <label
            >Recipient name<input name="addrRecipient" [(ngModel)]="addrRecipient" required
          /></label>
          <label>Phone<input name="addrPhone" [(ngModel)]="addrPhone" required /></label>
          <label>Address line 1<input name="addrLine1" [(ngModel)]="addrLine1" required /></label>
          <label>Address line 2<input name="addrLine2" [(ngModel)]="addrLine2" /></label>
          <label>City<input name="addrCity" [(ngModel)]="addrCity" required /></label>
          <label
            >Country
            <select
              name="addrCountryId"
              [(ngModel)]="addrCountryId"
              (ngModelChange)="loadStates($event)"
            >
              <option value="">Select country</option>
              @for (c of countries(); track c.id) {
                <option [value]="c.id">{{ c.name }} ({{ c.code }})</option>
              }
            </select>
          </label>
          <label
            >State / District
            <select name="addrStateId" [(ngModel)]="addrStateId">
              <option value="">Select state</option>
              @for (s of states(); track s.id) {
                <option [value]="s.id">{{ s.name }}</option>
              }
            </select>
          </label>
          <label>Postal code<input name="addrPostal" [(ngModel)]="addrPostal" /></label>
          <div><button type="submit">Save address</button></div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Label</th>
                <th>Recipient</th>
                <th>Phone</th>
                <th>Address</th>
                <th>City</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (a of addresses(); track a.id) {
                <tr>
                  <td>{{ a.label }}</td>
                  <td>{{ a.recipientName }}</td>
                  <td>{{ a.phoneNumber }}</td>
                  <td>{{ a.line1 }} {{ a.line2 }}</td>
                  <td>{{ a.city }}</td>
                  <td>
                    <button type="button" class="danger" (click)="removeAddress(a)">Delete</button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>Users</h2>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Email</th>
                <th>Name</th>
                <th>Phone</th>
                <th>Employee ID</th>
                <th>Status</th>
                <th>MFA</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (u of users(); track u.id) {
                <tr>
                  <td>{{ u.email }}</td>
                  <td>{{ u.displayName }}</td>
                  <td>{{ u.phoneNumber || '-' }}</td>
                  <td>{{ u.employeeId || '-' }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-active]="u.userStatus === 'Active'"
                      [class.status-suspended]="u.userStatus === 'Suspended'"
                      >{{ u.userStatus }}</span
                    >
                  </td>
                  <td>{{ u.mfaEnabled ? 'Enabled' : 'Disabled' }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editUser(u)">Edit</button>
                    <button type="button" class="secondary" (click)="toggleMfa(u)">
                      {{ u.mfaEnabled ? 'Disable MFA' : 'Enable MFA' }}
                    </button>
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
        @if (editingUser()) {
          <div class="card" style="background: var(--erp-surface-alt)">
            <h3>Edit user — {{ editingUser()!.email }}</h3>
            <form (ngSubmit)="saveUser()" class="form-grid">
              <label>Display name<input name="euName" [(ngModel)]="euName" required /></label>
              <label
                >Email<input name="euEmail" type="email" [(ngModel)]="euEmail" required
              /></label>
              <label>Phone<input name="euPhone" type="tel" [(ngModel)]="euPhone" required /></label>
              <label>Employee ID<input name="euEmployee" [(ngModel)]="euEmployee" /></label>
              <label>Preferred language<input name="euLang" [(ngModel)]="euLang" /></label>
              <div class="actions">
                <button type="submit">Save user</button>
                <button type="button" class="secondary" (click)="editingUser.set(null)">
                  Cancel
                </button>
              </div>
            </form>
            <form (ngSubmit)="resetPassword()" class="form-grid">
              <label
                >New password (reset)<input
                  name="euPassword"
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
  `,
})
export class PlatformTenantDetailComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PlatformAdminService);
  private readonly tenantsProxy = inject(TenantsService);
  tenantId = '';
  readonly error = signal('');
  readonly message = signal('');
  readonly tenant = signal<any>(null);
  readonly domains = signal<any[]>([]);
  readonly addresses = signal<any[]>([]);
  readonly users = signal<any[]>([]);
  readonly countries = signal<any[]>([]);
  readonly states = signal<any[]>([]);
  readonly editingUser = signal<any>(null);
  newDomain = '';
  addrLabel = 'Primary';
  addrRecipient = '';
  addrPhone = '';
  addrLine1 = '';
  addrLine2 = '';
  addrCity = '';
  addrCountryId = '';
  addrStateId = '';
  addrPostal = '';
  euName = '';
  euEmail = '';
  euPhone = '';
  euEmployee = '';
  euLang = 'en';
  euPassword = '';

  async ngOnInit(): Promise<void> {
    this.tenantId = this.route.snapshot.paramMap.get('id') ?? '';
    const countries: any = await firstValueFrom(this.api.getCountries()).catch(() => []);
    this.countries.set(Array.isArray(countries) ? countries : []);
    const bd = this.countries().find((c) => c.code === 'BD');
    if (bd) {
      this.addrCountryId = bd.id;
      await this.loadStates(bd.id);
    }
    await this.load();
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const detail: any = await firstValueFrom(this.api.getTenantDetail(this.tenantId));
      this.tenant.set(detail?.tenant ?? null);
      this.domains.set(detail?.domains ?? []);
      this.addresses.set(detail?.addresses ?? []);
      const users: any = await firstValueFrom(
        this.tenantsProxy.getPlatformTenantsByIdUsers(this.tenantId, 1, 100),
      );
      this.users.set(users?.items ?? (Array.isArray(users) ? users : []));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async loadStates(countryId: string): Promise<void> {
    if (!countryId) {
      this.states.set([]);
      return;
    }
    const states: any = await firstValueFrom(this.api.getStates(countryId)).catch(() => []);
    this.states.set(Array.isArray(states) ? states : []);
  }

  async addDomain(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.tenantsProxy.postTenantsByIdDomains(this.tenantId, { domain: this.newDomain }),
      );
      this.message.set('Domain added');
      this.newDomain = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async removeDomain(domain: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.api.deleteTenantDomain(this.tenantId, domain.id));
      this.message.set('Domain removed');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async saveAddress(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.savePlatformAddress({
          tenantId: this.tenantId,
          ownerType: 'Tenant',
          ownerId: this.tenantId,
          label: this.addrLabel,
          recipientName: this.addrRecipient,
          phoneNumber: this.addrPhone,
          line1: this.addrLine1,
          line2: this.addrLine2 || null,
          city: this.addrCity,
          countryId: this.addrCountryId || null,
          stateProvinceId: this.addrStateId || null,
          postalCode: this.addrPostal || null,
          isDefault: true,
        }),
      );
      this.message.set('Address saved');
      this.addrLine1 = '';
      this.addrLine2 = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async removeAddress(address: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.api.deletePlatformAddress(address.id));
      this.message.set('Address deleted');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  editUser(u: any): void {
    this.editingUser.set(u);
    this.euName = u.displayName;
    this.euEmail = u.email;
    this.euPhone = u.phoneNumber || '';
    this.euEmployee = u.employeeId || '';
    this.euLang = u.preferredLanguage || 'en';
    this.euPassword = '';
  }

  async saveUser(): Promise<void> {
    const u = this.editingUser();
    if (!u) return;
    this.error.set('');
    this.message.set('');
    try {
      const result: any = await firstValueFrom(
        this.api.updatePlatformUser(u.id, {
          tenantId: this.tenantId,
          displayName: this.euName,
          email: this.euEmail,
          phoneNumber: this.euPhone,
          employeeId: this.euEmployee || null,
          preferredLanguage: this.euLang,
          status: null,
        }),
      );
      this.message.set(`User ${result.email} updated`);
      this.editingUser.set(null);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async resetPassword(): Promise<void> {
    const u = this.editingUser();
    if (!u) return;
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.resetPlatformUserPassword(u.id, {
          tenantId: this.tenantId,
          newPassword: this.euPassword,
        }),
      );
      this.message.set(`Password reset for ${u.email}`);
      this.euPassword = '';
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async toggleMfa(u: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.setPlatformUserMfa(u.id, { tenantId: this.tenantId, enabled: !u.mfaEnabled }),
      );
      this.message.set(`MFA ${!u.mfaEnabled ? 'enabled' : 'disabled'} for ${u.email}`);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
