import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-company-profile',
  imports: [FormsModule],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>Company Profile & Addresses</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      @if (usage(); as u) {
        <div class="kpi-grid">
          <article class="kpi">
            <div class="kpi-label">Tenant</div>
            <div class="kpi-value" style="font-size:1.1rem">
              {{ profile()?.code }} - {{ profile()?.name }}
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Plan</div>
            <div class="kpi-value" style="font-size:1.1rem">{{ u.planCode }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Users / Max Users</div>
            <div class="kpi-value" style="font-size:1.4rem">
              {{ u.currentUsers }} / {{ u.maxUsers }}
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Remaining seats</div>
            <div class="kpi-value" style="font-size:1.4rem">
              {{ Math.max(0, (u.maxUsers || 0) - (u.currentUsers || 0)) }}
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Currency / Timezone</div>
            <div class="kpi-value" style="font-size:1rem">{{ u.currency }} / {{ u.timeZone }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Languages</div>
            <div class="kpi-value" style="font-size:1rem">
              {{ u.defaultLanguage }} ({{ u.supportedLanguages }})
            </div>
          </article>
        </div>
      }
      <section class="card">
        <h2>Company profile</h2>
        <form (ngSubmit)="saveProfile()" class="form-grid">
          <label>Company name<input name="cpName" [(ngModel)]="name" required /></label>
          <label>Legal name<input name="cpLegalName" [(ngModel)]="legalName" required /></label>
          <label
            >Registration details<input
              name="cpRegistration"
              [(ngModel)]="registrationDetails"
              placeholder="Trade license / TIN / BIN / registration no."
          /></label>
          <label
            >Default language
            <select name="cpLanguage" [(ngModel)]="defaultLanguage">
              <option value="en">en</option>
              <option value="bn-BD">bn-BD</option>
            </select>
          </label>
          <label
            >Timezone
            <select name="cpTimeZone" [(ngModel)]="timeZone">
              <option value="Asia/Dhaka">Asia/Dhaka (BST)</option>
              <option value="Asia/Kolkata">Asia/Kolkata</option>
              <option value="UTC">UTC</option>
            </select>
          </label>
          <div><button type="submit">Save company profile</button></div>
        </form>
        <p class="muted">
          Country {{ profile()?.country }} · Currency {{ profile()?.currency }} · Status
          {{ profile()?.status }}
        </p>
      </section>

      <section class="card">
        <h2>Assigned domains</h2>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Domain</th>
                <th>Created</th>
              </tr>
            </thead>
            <tbody>
              @for (d of domains(); track d.id) {
                <tr>
                  <td>{{ d.domain }}</td>
                  <td>{{ formatDate(d.createdAtUtc) }}</td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="2" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>Company / office addresses</h2>
        <form (ngSubmit)="saveAddress()" class="form-grid">
          <label>Label<input name="cpAddrLabel" [(ngModel)]="addrLabel" /></label>
          <label
            >Recipient / office name<input
              name="cpAddrRecipient"
              [(ngModel)]="addrRecipient"
              required
          /></label>
          <label>Phone<input name="cpAddrPhone" [(ngModel)]="addrPhone" required /></label>
          <label>Address line 1<input name="cpAddrLine1" [(ngModel)]="addrLine1" required /></label>
          <label>Address line 2<input name="cpAddrLine2" [(ngModel)]="addrLine2" /></label>
          <label
            >City / District
            <select name="cpAddrCity" [(ngModel)]="addrCity" required>
              <option value="">Select district</option>
              @for (s of states(); track s.id) {
                <option [value]="s.name">{{ s.name }}</option>
              }
            </select>
          </label>
          <label
            >Country
            <select
              name="cpAddrCountry"
              [(ngModel)]="addrCountryId"
              (ngModelChange)="loadStates($event)"
              required
            >
              @for (c of countries(); track c.id) {
                <option [value]="c.id">{{ c.name }} ({{ c.code }})</option>
              }
            </select>
          </label>
          <label
            >District / State
            <select name="cpAddrState" [(ngModel)]="addrStateId">
              <option value="">Select state/district</option>
              @for (s of states(); track s.id) {
                <option [value]="s.id">{{ s.name }}</option>
              }
            </select>
          </label>
          <label>Postal code<input name="cpAddrPostal" [(ngModel)]="addrPostal" /></label>
          <div class="actions">
            <button type="submit">
              {{ editingAddressId ? 'Update address' : 'Save address' }}
            </button>
            @if (editingAddressId) {
              <button type="button" class="secondary" (click)="resetAddress()">Cancel</button>
            }
          </div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Label</th>
                <th>Recipient</th>
                <th>Phone</th>
                <th>Address</th>
                <th>District / City</th>
                <th>Default</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (a of tenantAddresses(); track a.id) {
                <tr>
                  <td>{{ a.label }}</td>
                  <td>{{ a.recipientName }}</td>
                  <td>{{ a.phoneNumber }}</td>
                  <td>{{ a.line1 }} {{ a.line2 }}</td>
                  <td>{{ a.city }}</td>
                  <td>{{ a.isDefault ? 'Yes' : 'No' }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editAddress(a)">Edit</button
                    ><button type="button" class="danger" (click)="deleteAddress(a)">Delete</button>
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
      </section>

      <section class="card">
        <h2>Onboarding legal document checklist</h2>
        <form (ngSubmit)="saveRequirement()" class="form-grid">
          <label
            >Category<input
              name="ldCategory"
              [(ngModel)]="reqCategory"
              placeholder="Garments / IT / General"
              required
          /></label>
          <label
            >Document name<input
              name="ldName"
              [(ngModel)]="reqDocument"
              placeholder="Trade License / TIN / BIN / Factory License"
              required
          /></label>
          <label class="check"
            ><input type="checkbox" name="ldRequired" [(ngModel)]="reqIsRequired" /> Required</label
          >
          <div class="actions">
            <button type="submit">
              {{ editingReqId ? 'Update requirement' : 'Add requirement' }}
            </button>
            @if (editingReqId) {
              <button type="button" class="secondary" (click)="resetRequirement()">Cancel</button>
            }
          </div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Category</th>
                <th>Document</th>
                <th>Required</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (r of requirements(); track r.id) {
                <tr>
                  <td>{{ r.category }}</td>
                  <td>{{ r.documentName }}</td>
                  <td>{{ r.isRequired ? 'Yes' : 'No' }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editRequirement(r)">
                      Edit</button
                    ><button type="button" class="danger" (click)="deleteRequirement(r)">
                      Delete
                    </button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="4" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    </div>
  `,
})
export class CompanyProfileComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly admin = inject(PlatformAdminService);
  private readonly tenants = inject(TenantsService);
  readonly error = signal('');
  readonly message = signal('');
  readonly profile = signal<any>(null);
  readonly usage = signal<any>(null);
  readonly domains = signal<any[]>([]);
  readonly tenantAddresses = signal<any[]>([]);
  readonly requirements = signal<any[]>([]);
  readonly countries = signal<any[]>([]);
  readonly states = signal<any[]>([]);
  name = '';
  legalName = '';
  registrationDetails = '';
  defaultLanguage = 'en';
  timeZone = 'Asia/Dhaka';
  editingAddressId = '';
  addrLabel = 'Primary';
  addrRecipient = '';
  addrPhone = '';
  addrLine1 = '';
  addrLine2 = '';
  addrCity = '';
  addrCountryId = '';
  addrStateId = '';
  addrPostal = '';
  editingReqId = '';
  reqCategory = '';
  reqDocument = '';
  reqIsRequired = true;
  readonly Math = Math;

  async ngOnInit(): Promise<void> {
    const countries: any = await firstValueFrom(this.admin.getCountries()).catch(() => []);
    this.countries.set(Array.isArray(countries) ? countries : []);
    const bd = this.countries().find((c) => c.code === 'BD');
    if (bd) {
      this.addrCountryId = bd.id;
      await this.loadStates(bd.id);
    }
    await this.load();
  }

  formatDate(v: string | null | undefined): string {
    return v ? String(v).slice(0, 10) : '-';
  }

  async loadStates(countryId: string): Promise<void> {
    if (!countryId) {
      this.states.set([]);
      return;
    }
    const states: any = await firstValueFrom(this.admin.getStates(countryId)).catch(() => []);
    this.states.set(Array.isArray(states) ? states : []);
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const [profile, usage, domains, addresses, requirements] = await Promise.all([
        firstValueFrom(this.admin.getTenantCompanyProfile()),
        firstValueFrom(this.tenants.getTenantsCurrentUsage()),
        firstValueFrom(this.admin.getTenantCompanyDomains()).catch(() => []),
        firstValueFrom(this.admin.getTenantCompanyAddresses()).catch(() => []),
        firstValueFrom(this.tenants.getTenantsCurrentLegalDocumentRequirements()).catch(() => []),
      ]);
      this.profile.set(profile);
      this.usage.set(usage);
      this.domains.set(Array.isArray(domains) ? domains : []);
      this.tenantAddresses.set(Array.isArray(addresses) ? addresses : []);
      this.requirements.set(Array.isArray(requirements) ? requirements : []);
      if (profile) {
        this.name = profile.name ?? '';
        this.legalName = profile.legalName ?? '';
        this.registrationDetails = profile.registrationDetails ?? '';
        this.defaultLanguage = profile.defaultLanguage ?? 'en';
        this.timeZone = profile.timeZone ?? 'Asia/Dhaka';
      }
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async run(action: () => Promise<unknown>, ok: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(ok);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  saveProfile(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.admin.updateTenantCompanyProfile({
            name: this.name,
            legalName: this.legalName,
            registrationDetails: this.registrationDetails,
            defaultLanguage: this.defaultLanguage,
            timeZone: this.timeZone,
          }),
        ),
      'Company profile updated',
    );
  }

  resetAddress(): void {
    this.editingAddressId = '';
    this.addrLabel = 'Primary';
    this.addrRecipient = '';
    this.addrPhone = '';
    this.addrLine1 = '';
    this.addrLine2 = '';
    this.addrCity = '';
    this.addrStateId = '';
    this.addrPostal = '';
  }

  editAddress(a: any): void {
    this.editingAddressId = a.id;
    this.addrLabel = a.label ?? 'Primary';
    this.addrRecipient = a.recipientName ?? '';
    this.addrPhone = a.phoneNumber ?? '';
    this.addrLine1 = a.line1 ?? '';
    this.addrLine2 = a.line2 ?? '';
    this.addrCity = a.city ?? '';
    this.addrCountryId = a.countryId ?? this.addrCountryId;
    this.addrStateId = a.stateProvinceId ?? '';
    this.addrPostal = a.postalCode ?? '';
  }

  saveAddress(): Promise<void> {
    return this.run(async () => {
      await firstValueFrom(
        this.admin.saveTenantAddress({
          id: this.editingAddressId || null,
          ownerType: 'Tenant',
          ownerId: null,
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
      this.resetAddress();
    }, 'Company address saved');
  }

  deleteAddress(a: any): Promise<void> {
    return this.run(
      () => firstValueFrom(this.admin.deleteTenantAddress(a.id)),
      'Company address deleted',
    );
  }

  resetRequirement(): void {
    this.editingReqId = '';
    this.reqCategory = '';
    this.reqDocument = '';
    this.reqIsRequired = true;
  }
  editRequirement(r: any): void {
    this.editingReqId = r.id;
    this.reqCategory = r.category;
    this.reqDocument = r.documentName;
    this.reqIsRequired = r.isRequired;
  }

  saveRequirement(): Promise<void> {
    return this.run(async () => {
      const body = {
        category: this.reqCategory,
        documentName: this.reqDocument,
        isRequired: this.reqIsRequired,
      };
      if (this.editingReqId)
        await firstValueFrom(
          this.tenants.putTenantsCurrentLegalDocumentRequirementsById(this.editingReqId, body),
        );
      else await firstValueFrom(this.tenants.postTenantsCurrentLegalDocumentRequirements(body));
      this.resetRequirement();
    }, 'Legal document requirement saved');
  }

  deleteRequirement(r: any): Promise<void> {
    return this.run(
      () => firstValueFrom(this.tenants.deleteTenantsCurrentLegalDocumentRequirementsById(r.id)),
      'Legal document requirement deleted',
    );
  }
}
