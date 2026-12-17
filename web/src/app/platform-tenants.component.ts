import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-tenants',
  imports: [FormsModule, PagerComponent],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformTenants') }}</h1>
        <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="success" role="status">{{ message() }}</p> }
      @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }

      <section class="card">
        <form (ngSubmit)="registerTenant()">
          <h2>Register tenant</h2>
          <div class="form-grid">
            <label>Code<input name="registerCode" [(ngModel)]="registerCode" required /></label>
            <label>Name<input name="registerName" [(ngModel)]="registerName" required /></label>
            <label>Legal name<input name="registerLegalName" [(ngModel)]="registerLegalName" /></label>
            <label>Domain<input name="registerDomain" [(ngModel)]="registerDomain" /></label>
          </div>
          <button type="submit">Register tenant</button>
        </form>
        <hr />
        <form (ngSubmit)="provisionTenant()">
          <h2>Provision tenant</h2>
          <div class="form-grid">
            <label>Tenant
              <select name="provisionTenantId" [(ngModel)]="selectedTenantId">
                <option value="">{{ i18n.t('common.select') }}</option>
                @for (t of tenants(); track t.id) {
                  <option [value]="t.id">{{ t.code }} - {{ t.name }}</option>
                }
              </select>
            </label>
            <label>Plan
              <select name="provisionPlan" [(ngModel)]="provisionPlan">
                <option>Standard</option>
                <option>Enterprise</option>
              </select>
            </label>
            <label>Owner email<input name="provisionOwnerEmail" type="email" [(ngModel)]="provisionOwnerEmail" /></label>
            <label>Legal category<input name="provisionLegalCategory" [(ngModel)]="provisionLegalCategory" /></label>
          </div>
          <button type="submit">Provision tenant</button>
        </form>
        <hr />
        <form (ngSubmit)="addDomain()">
          <h2>Add domain</h2>
          <div class="form-grid">
            <label>Tenant
              <select name="domainTenantId" [(ngModel)]="selectedTenantId">
                <option value="">{{ i18n.t('common.select') }}</option>
                @for (t of tenants(); track t.id) {
                  <option [value]="t.id">{{ t.code }}</option>
                }
              </select>
            </label>
            <label>Domain<input name="domainName" [(ngModel)]="domainName" /></label>
          </div>
          <button type="submit">Add domain</button>
        </form>
      </section>

      <section class="card">
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label>{{ i18n.t('common.search') }}
            <input name="tenantSearch" [(ngModel)]="search" [placeholder]="i18n.t('common.search')" />
          </label>
          <div>
            <button type="submit">{{ i18n.t('common.search') }}</button>
          </div>
        </form>
        <table>
          <thead>
            <tr>
              <th>{{ i18n.t('common.code') }}</th>
              <th>{{ i18n.t('common.name') }}</th>
              <th>{{ i18n.t('common.status') }}</th>
              <th>Country</th>
              <th>Currency</th>
              <th>Timezone</th>
              <th>Plan</th>
              <th>Max users</th>
              <th>{{ i18n.t('common.actions') }}</th>
            </tr>
          </thead>
          <tbody>
            @for (t of tenants(); track t.id) {
              <tr>
                <td>{{ t.code }}</td>
                <td>{{ t.name }}</td>
                <td>{{ t.status }}</td>
                <td>{{ t.country }}</td>
                <td>{{ t.currency }}</td>
                <td>{{ t.timeZone }}</td>
                <td>{{ t.planCode }}</td>
                <td>{{ t.maxUsers }}</td>
                <td class="actions">
                  <button type="button" class="secondary" (click)="selectTenant(t.id)">Usage</button>
                  <button type="button" class="secondary" (click)="tenantAction(t.id, 'suspend')">{{ i18n.t('common.suspend') }}</button>
                  <button type="button" class="secondary" (click)="tenantAction(t.id, 'reactivate')">{{ i18n.t('common.reactivate') }}</button>
                  <button type="button" class="secondary" (click)="tenantAction(t.id, 'retire')">{{ i18n.t('common.retire') }}</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="9" class="muted">{{ i18n.t('common.noData') }}</td></tr>
            }
          </tbody>
        </table>
        <app-pager [page]="page()" [pageSize]="pageSize()" [totalCount]="totalCount()" (pageChange)="changePage($event)" />
        @if (usage()) {
          <pre class="code-block">{{ usage() }}</pre>
        }
      </section>
    </div>
  `,
})
export class PlatformTenantsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly tenantsProxy = inject(TenantsService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly tenants = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly totalCount = signal(0);
  readonly usage = signal('');
  search = '';
  selectedTenantId = '';
  registerCode = '';
  registerName = '';
  registerLegalName = '';
  registerDomain = '';
  provisionPlan = 'Standard';
  provisionOwnerEmail = '';
  provisionLegalCategory = '';
  domainName = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(
        this.tenantsProxy.getPlatformTenants(this.page(), this.pageSize(), this.search || undefined),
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
      if (!this.selectedTenantId && this.tenants().length) this.selectedTenantId = this.tenants()[0].id;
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
          this.tenantsProxy.postTenantsByIdDomains(this.selectedTenantId, { domain: this.domainName }),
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
      this.usage.set(JSON.stringify(await firstValueFrom(this.tenantsProxy.getPlatformTenantsByIdUsage(id)), null, 2));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
