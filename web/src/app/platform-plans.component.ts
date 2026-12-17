import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { TenantsService } from './proxy/api/tenants.service';

@Component({
  selector: 'app-platform-plans',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformPlans') }}</h1>
        <div class="actions">
          <button type="button" (click)="openCreate()">New plan</button>
          <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
        </div>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="success" role="status">{{ message() }}</p> }
      @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }

      <section class="card">
        <p class="muted">Plans are dynamic and stored in the database. Existing tenants keep their current plan when a plan is deactivated; new provisioning requires an active plan. Plans cannot be deleted.</p>
        <div class="table-wrap">
          <table class="paged-table">
            <thead><tr><th>Code</th><th>Name</th><th>Max users</th><th>Features</th><th>Status</th><th>Created</th><th>{{ i18n.t('common.actions') }}</th></tr></thead>
            <tbody>
              @for (p of plans(); track p.id) {
                <tr>
                  <td><strong>{{ p.code }}</strong></td>
                  <td>{{ p.name }}</td>
                  <td>{{ p.maxUsers }}</td>
                  <td>{{ p.featuresJson }}</td>
                  <td><span class="status-badge" [class.status-active]="p.isActive" [class.status-inactive]="!p.isActive">{{ p.isActive ? 'Active' : 'Inactive' }}</span></td>
                  <td>{{ p.createdAtUtc | date: 'yyyy-MM-dd' }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="openEdit(p)">Edit</button>
                    @if (p.isActive) {
                      <button type="button" class="secondary" (click)="setActive(p, false)">Deactivate</button>
                    } @else {
                      <button type="button" (click)="setActive(p, true)">Activate</button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td></tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      @if (formOpen()) {
        <div class="modal-backdrop" (click)="closeForm()">
          <section class="modal-card" role="dialog" aria-modal="true" aria-labelledby="plan-form-title" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2 id="plan-form-title">{{ editingId() ? 'Edit plan' : 'New plan' }}</h2>
              <button type="button" class="ghost" (click)="closeForm()" aria-label="Close">&times;</button>
            </div>
            <form (ngSubmit)="save()">
              <div class="form-grid">
                <label>Code<input name="planCode" [(ngModel)]="planCode" [disabled]="!!editingId()" required /></label>
                <label>Name<input name="planName" [(ngModel)]="planName" required /></label>
                <label>Max users<input name="planMaxUsers" type="number" min="1" [(ngModel)]="planMaxUsers" required /></label>
                <label class="check"><input name="planActive" type="checkbox" [(ngModel)]="planActive" /> Active</label>
              </div>
              <label>Features JSON
                <textarea name="planFeatures" rows="4" [(ngModel)]="planFeatures" style="width: 100%; padding: 0.65rem; border: 1px solid var(--erp-input-border); border-radius: 8px; background: var(--erp-surface); color: var(--erp-text)"></textarea>
              </label>
              <p class="form-hint">Example: ["module:core.identity","module:core.organization"]. Existing tenants are not modified by plan edits.</p>
              <div class="modal-actions">
                <button type="button" class="secondary" (click)="closeForm()">{{ i18n.t('common.cancel') }}</button>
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
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(this.tenantsProxy.getPlatformPlans());
      this.plans.set(Array.isArray(result) ? result : result?.items ?? []);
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
    this.planActive = true;
    this.formOpen.set(true);
  }

  openEdit(plan: any): void {
    this.editingId.set(plan.id);
    this.planCode = plan.code;
    this.planName = plan.name;
    this.planMaxUsers = Number(plan.maxUsers);
    this.planFeatures = plan.featuresJson || '[]';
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
            featuresJson: this.planFeatures,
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
            featuresJson: this.planFeatures,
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
