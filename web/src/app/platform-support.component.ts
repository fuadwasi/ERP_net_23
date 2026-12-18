import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { PagedApiService } from './paged-api.service';
import { TableBarComponent } from './table-bar.component';
import { SupportAccessService } from './proxy/api/support-access.service';

@Component({
  selector: 'app-platform-support',
  imports: [FormsModule, TableBarComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformSupport') }}</h1>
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
      <section class="card">
        <form (ngSubmit)="requestSupportGrant()">
          <div class="form-grid">
            <label>Tenant ID<input name="grantTenantId" [(ngModel)]="grantTenantId" /></label>
            <label
              >Support engineer user ID<input name="grantEngineerId" [(ngModel)]="grantEngineerId"
            /></label>
            <label>Purpose<input name="grantPurpose" [(ngModel)]="grantPurpose" /></label>
            <label
              >Scope permissions (csv)<input name="grantScopes" [(ngModel)]="grantScopes"
            /></label>
          </div>
          <button type="submit">Request support grant</button>
        </form>
      </section>
      <section class="card">
        <h2>Support access grants</h2>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>Tenant</th>
                <th>Support engineer</th>
                <th>Requested by</th>
                <th>Purpose</th>
                <th>Scope</th>
                <th>Status</th>
                <th>Expires</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (g of grants(); track g.id) {
                <tr>
                  <td>
                    <code style="font-size:.72rem">{{ g.tenantId }}</code>
                  </td>
                  <td>
                    <code style="font-size:.72rem">{{ g.supportEngineerUserId }}</code>
                  </td>
                  <td>
                    <code style="font-size:.72rem">{{ g.requestedByUserId }}</code>
                  </td>
                  <td>{{ g.purpose }}</td>
                  <td>{{ g.scopePermissionsCsv }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-active]="g.status === 'Active'"
                      [class.status-pending]="g.status === 'Pending'"
                      [class.status-suspended]="g.status === 'Revoked' || g.status === 'Expired'"
                      >{{ g.status }}</span
                    >
                  </td>
                  <td>{{ g.expiresAtUtc }}</td>
                  <td class="actions">
                    @if (g.status === 'Active') {
                      <button type="button" class="secondary" (click)="assumeGrant(g)">
                        Assume
                      </button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
          <app-table-bar
            tableKey="platform-support"
            label="Support grants"
            [search]="searchDraft"
            [sortBy]="sortBy"
            [sortDir]="sortDir"
            [sortFields]="['tenantId', 'purpose', 'status', 'expiresAtUtc']"
            [page]="page()"
            [pageSize]="pageSize()"
            [totalCount]="total()"
            (searchChange)="searchDraft = $event"
            (searchApply)="applySearch()"
            (sortByChange)="changeSort($event)"
            (sortDirToggle)="toggleSortDir()"
            (pageSizeChange)="changePageSize($event)"
            (pageChange)="changePage($event)"
          />
        </div>
        @if (assumedToken()) {
          <h3>Assumed support token (expires soon)</h3>
          <pre class="code-block">{{ assumedToken() }}</pre>
        }
      </section>
    </div>
  `,
})
export class PlatformSupportComponent implements OnInit {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly supportAccessProxy = inject(SupportAccessService);
  private readonly pagedApi = inject(PagedApiService);
  readonly error = signal('');
  readonly message = signal('');
  readonly grants = signal<any[]>([]);
  readonly assumedToken = signal('');
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly total = signal(0);
  searchDraft = '';
  search = '';
  sortBy = '';
  sortDir = 'asc';
  grantTenantId = '';
  grantEngineerId = '';
  grantPurpose = '';
  grantScopes = 'users.read';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  applySearch(): void {
    this.search = this.searchDraft.trim();
    this.page.set(1);
    void this.load();
  }
  changeSort(field: string): void {
    this.sortBy = field;
    this.page.set(1);
    void this.load();
  }
  toggleSortDir(): void {
    this.sortDir = this.sortDir === 'asc' ? 'desc' : 'asc';
    this.page.set(1);
    void this.load();
  }
  changePageSize(size: number): void {
    this.pageSize.set(Number(size) || 20);
    this.page.set(1);
    void this.load();
  }
  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const params: any = { page: this.page(), pageSize: this.pageSize() };
      if (this.search) params.search = this.search;
      if (this.sortBy) {
        params.sortBy = this.sortBy;
        params.sortDir = this.sortDir;
      }
      const result: any = await firstValueFrom(
        this.pagedApi.get('/api/app/platform/support-access/grants', params),
      );
      const items = Array.isArray(result) ? result : (result?.items ?? []);
      this.grants.set(items);
      this.total.set(Number(result?.totalCount ?? items.length));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async requestSupportGrant(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.supportAccessProxy.postPlatformSupportAccessGrants({
          tenantId: this.grantTenantId,
          supportEngineerUserId: this.grantEngineerId || this.api.user()?.id,
          purpose: this.grantPurpose,
          scopePermissions: this.grantScopes
            .split(',')
            .map((x) => x.trim())
            .filter(Boolean),
        }),
      );
      this.message.set('Support access grant requested');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async assumeGrant(g: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    this.assumedToken.set('');
    try {
      const result: any = await firstValueFrom(
        this.supportAccessProxy.postPlatformSupportAccessGrantsByIdAssume(g.id, g.tenantId),
      );
      this.assumedToken.set(result?.accessToken ?? '');
      this.message.set(
        `Support access assumed for tenant ${g.tenantId} until ${result?.expiresAtUtc ?? ''}`,
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
