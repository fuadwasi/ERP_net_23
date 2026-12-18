import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { PagedApiService } from './paged-api.service';
import { TableBarComponent } from './table-bar.component';
import { I18nService } from './i18n.service';
import { TenantsService } from './proxy/api/tenants.service';
import { ModulesService } from './proxy/api/modules.service';

@Component({
  selector: 'app-platform-plans',
  imports: [FormsModule, DatePipe, TableBarComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformPlans') }}</h1>
        <div class="actions">
          <button type="button" (click)="openCreate()">New plan</button>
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
        <p class="muted">
          Plans are dynamic and stored in the database. Existing tenants keep their current plan
          when a plan is deactivated; new provisioning requires an active plan. Plans cannot be
          deleted.
        </p>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>Code</th>
                <th>Name</th>
                <th>Max users</th>
                <th>Features</th>
                <th>Status</th>
                <th>Created</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (p of plans(); track p.id) {
                <tr>
                  <td>
                    <strong>{{ p.code }}</strong>
                  </td>
                  <td>{{ p.name }}</td>
                  <td>{{ p.maxUsers }}</td>
                  <td>{{ featureSummary(p.featuresJson) }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-active]="p.isActive"
                      [class.status-inactive]="!p.isActive"
                      >{{ p.isActive ? 'Active' : 'Inactive' }}</span
                    >
                  </td>
                  <td>{{ p.createdAtUtc | date: 'yyyy-MM-dd' }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="openEdit(p)">Edit</button>
                    @if (p.isActive) {
                      <button type="button" class="secondary" (click)="setActive(p, false)">
                        Deactivate
                      </button>
                    } @else {
                      <button type="button" (click)="setActive(p, true)">Activate</button>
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
          <app-table-bar
            tableKey="plans"
            label="Plans"
            [search]="searchDraft"
            [sortBy]="sortBy"
            [sortDir]="sortDir"
            [sortFields]="['code', 'name', 'maxUsers', 'isActive']"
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
      </section>

      @if (formOpen()) {
        <div class="modal-backdrop" (click)="closeForm()">
          <section
            class="modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="plan-form-title"
            (click)="$event.stopPropagation()"
          >
            <div class="modal-header">
              <h2 id="plan-form-title">{{ editingId() ? 'Edit plan' : 'New plan' }}</h2>
              <button type="button" class="ghost" (click)="closeForm()" aria-label="Close">
                &times;
              </button>
            </div>
            <form (ngSubmit)="save()">
              <div class="form-grid">
                <label
                  >Code<input
                    name="planCode"
                    [(ngModel)]="planCode"
                    [disabled]="!!editingId()"
                    required
                /></label>
                <label>Name<input name="planName" [(ngModel)]="planName" required /></label>
                <label
                  >Max users<input
                    name="planMaxUsers"
                    type="number"
                    min="1"
                    [(ngModel)]="planMaxUsers"
                    required
                /></label>
                <label class="check"
                  ><input name="planActive" type="checkbox" [(ngModel)]="planActive" />
                  Active</label
                >
              </div>
              <h3>Included modules</h3>
              <div class="form-grid">
                @for (m of modules(); track m.moduleId) {
                  <label class="check">
                    <input
                      type="checkbox"
                      [name]="'plan-mod-' + m.moduleId"
                      [checked]="selectedFeatures().includes(featureKey(m.moduleId))"
                      (change)="toggleFeature(featureKey(m.moduleId), $event)"
                    />
                    <span
                      >{{ m.displayName }} <span class="muted">({{ m.moduleId }})</span></span
                    >
                  </label>
                }
              </div>
              <p class="form-hint">
                Modules are stored in plan features as <code>module:&lt;moduleId&gt;</code>.
                Existing tenants are not modified by plan edits.
              </p>
              <div class="modal-actions">
                <button type="button" class="secondary" (click)="closeForm()">
                  {{ i18n.t('common.cancel') }}
                </button>
                <button type="submit">{{ editingId() ? 'Save changes' : 'Create plan' }}</button>
              </div>
            </form>
          </section>
        </div>
      }
    </div>
  `,
})
export class PlatformPlansComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly tenantsProxy = inject(TenantsService);
  private readonly modulesProxy = inject(ModulesService);
  private readonly pagedApi = inject(PagedApiService);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly total = signal(0);
  searchDraft = '';
  search = '';
  sortBy = '';
  sortDir = 'asc';
  readonly modules = signal<any[]>([]);
  readonly selectedFeatures = signal<string[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly plans = signal<any[]>([]);
  readonly formOpen = signal(false);
  readonly editingId = signal<string | null>(null);
  planCode = '';
  planName = '';
  planMaxUsers = 100;
  planFeatures = '[]';
  planActive = true;

  async ngOnInit(): Promise<void> {
    await this.load();
    try {
      const result: any = await firstValueFrom(this.modulesProxy.getModules(1, 200));
      this.modules.set(Array.isArray(result) ? result : (result?.items ?? []));
    } catch {
      this.modules.set([]);
    }
  }

  featureKey(moduleId: string): string {
    return 'module:' + moduleId;
  }

  featureSummary(featuresJson: string | undefined): string {
    try {
      const values = JSON.parse(featuresJson || '[]') as string[];
      if (!Array.isArray(values) || values.length === 0) return '-';
      return values
        .map((v) => {
          const id = v.startsWith('module:') ? v.slice(7) : v;
          const mod = this.modules().find((m) => m.moduleId === id);
          return mod ? `${mod.displayName} (${id})` : v;
        })
        .join(', ');
    } catch {
      return featuresJson || '-';
    }
  }

  toggleFeature(key: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selectedFeatures.update((items) =>
      checked ? Array.from(new Set([...items, key])) : items.filter((x) => x !== key),
    );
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
    this.loading.set(true);
    this.error.set('');
    try {
      const params: any = { page: this.page(), pageSize: this.pageSize() };
      if (this.search) params.search = this.search;
      if (this.sortBy) {
        params.sortBy = this.sortBy;
        params.sortDir = this.sortDir;
      }
      const result: any = await firstValueFrom(
        this.pagedApi.get('/api/app/platform/plans', params),
      );
      const items = Array.isArray(result) ? result : (result?.items ?? []);
      this.plans.set(items);
      this.total.set(Number(result?.totalCount ?? items.length));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  openCreate(): void {
    this.editingId.set(null);
    this.planCode = '';
    this.planName = '';
    this.planMaxUsers = 100;
    this.planFeatures = '[]';
    this.selectedFeatures.set([]);
    this.planActive = true;
    this.formOpen.set(true);
  }

  openEdit(plan: any): void {
    this.editingId.set(plan.id);
    this.planCode = plan.code;
    this.planName = plan.name;
    this.planMaxUsers = Number(plan.maxUsers);
    this.planFeatures = plan.featuresJson || '[]';
    try {
      const parsed = JSON.parse(this.planFeatures);
      this.selectedFeatures.set(Array.isArray(parsed) ? parsed.map(String) : []);
    } catch {
      this.selectedFeatures.set([]);
    }
    this.planActive = !!plan.isActive;
    this.formOpen.set(true);
  }

  closeForm(): void {
    this.formOpen.set(false);
  }

  async save(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      if (this.editingId()) {
        await firstValueFrom(
          this.tenantsProxy.putPlatformPlansById(this.editingId()!, {
            name: this.planName,
            maxUsers: Number(this.planMaxUsers),
            featuresJson: JSON.stringify(this.selectedFeatures()),
            isActive: this.planActive,
          }),
        );
        this.message.set('Plan updated');
      } else {
        await firstValueFrom(
          this.tenantsProxy.postPlatformPlans({
            code: this.planCode,
            name: this.planName,
            maxUsers: Number(this.planMaxUsers),
            featuresJson: JSON.stringify(this.selectedFeatures()),
            isActive: this.planActive,
          }),
        );
        this.message.set('Plan created');
      }
      this.formOpen.set(false);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async setActive(plan: any, active: boolean): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        active
          ? this.tenantsProxy.postPlatformPlansByIdActivate(plan.id)
          : this.tenantsProxy.postPlatformPlansByIdDeactivate(plan.id),
      );
      this.message.set(`Plan ${plan.code} ${active ? 'activated' : 'deactivated'}`);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
