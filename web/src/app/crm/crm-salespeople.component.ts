import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, initials } from './crm-format';

@Component({
  selector: 'app-crm-salespeople',
  imports: [FormsModule],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.salespersonList') }}</span
          >
          <h1>{{ i18n.t('crm.salespersonList') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.salespeopleSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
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
      <section class="crm-metric-grid" aria-label="Salespeople metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.salespersonList') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">S</span>
          </div>
          <div class="crm-metric-value">{{ salespeople().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.records') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.active') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">✓</span>
          </div>
          <div class="crm-metric-value">{{ activeCount() }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.salespersonList') }}</p>
        </article>
      </section>
      <section class="crm-card crm-toolbar">
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label
            >{{ i18n.t('crm.search') }}
            <input
              name="salespersonSearch"
              [(ngModel)]="search"
              [placeholder]="i18n.t('crm.searchPlaceholder')"
          /></label>
          <div class="crm-toolbar-actions">
            <button type="submit" class="secondary">{{ i18n.t('common.search') }}</button>
          </div>
        </form>
      </section>
      <section class="crm-grid-2">
        <div class="crm-card crm-table-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.salespersonList') }}</h2>
              <p class="crm-card-subtitle">
                {{ salespeople().length }} · {{ i18n.t('crm.records') }}
              </p>
            </div>
          </div>
          @if (loading()) {
            <p class="muted">{{ i18n.t('crm.loading') }}</p>
          }
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ i18n.t('crm.code') }}</th>
                  <th>{{ i18n.t('crm.displayName') }}</th>
                  <th>{{ i18n.t('crm.active') }}</th>
                  <th>{{ i18n.t('crm.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (s of salespeople(); track s.id) {
                  <tr>
                    <td>
                      <span class="crm-badge crm-badge-neutral">{{ s.code }}</span>
                    </td>
                    <td>
                      <div class="crm-entity">
                        <span class="crm-avatar" aria-hidden="true">{{
                          initials(s.displayName)
                        }}</span>
                        <div class="crm-entity-text">
                          <span class="crm-entity-name">{{ s.displayName }}</span>
                          <span class="crm-entity-sub">{{
                            s.employeeReference || s.userId || '-'
                          }}</span>
                        </div>
                      </div>
                    </td>
                    <td>
                      <span class="crm-badge crm-badge-{{ s.isActive ? 'success' : 'danger' }}">
                        {{ s.isActive ? i18n.t('crm.active') : i18n.t('crm.inactive') }}
                      </span>
                    </td>
                    <td>
                      <div class="crm-table-actions">
                        <button type="button" class="secondary" (click)="editSalesperson(s)">
                          {{ i18n.t('crm.edit') }}
                        </button>
                        <button type="button" class="danger" (click)="deleteSalesperson(s.id)">
                          {{ i18n.t('crm.delete') }}
                        </button>
                      </div>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="4">
                      <div class="crm-empty">
                        <span class="crm-empty-icon" aria-hidden="true">◎</span>
                        <p class="crm-empty-title">{{ i18n.t('crm.noRecords') }}</p>
                        <p class="crm-empty-hint">{{ i18n.t('crm.addSalespersonHint') }}</p>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
        <section class="crm-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">
                {{
                  editingSalespersonId
                    ? i18n.t('crm.editSalesperson')
                    : i18n.t('crm.salespersonList')
                }}
              </h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.addSalespersonHint') }}</p>
            </div>
          </div>
          <form (ngSubmit)="addSalesperson()" class="crm-form-panel">
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.salespersonCode') }}
                <input name="salespersonCode" [(ngModel)]="salespersonCode" required
              /></label>
              <label
                >{{ i18n.t('crm.displayName') }}
                <input name="salespersonName" [(ngModel)]="salespersonName" required
              /></label>
              <label
                >{{ i18n.t('crm.userId') }}
                <input name="salespersonUserId" [(ngModel)]="salespersonUserId"
              /></label>
            </div>
            <div class="crm-form-actions">
              <button type="submit">
                {{ editingSalespersonId ? i18n.t('crm.update') : i18n.t('crm.addSalesperson') }}
              </button>
              @if (editingSalespersonId) {
                <button type="button" class="secondary" (click)="cancelEdit()">
                  {{ i18n.t('crm.cancelEdit') }}
                </button>
              }
            </div>
          </form>
        </section>
      </section>
    </div>
  `,
})
export class CrmSalespeopleComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly salespeople = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  salespersonCode = '';
  salespersonName = '';
  salespersonUserId = '';
  editingSalespersonId = '';
  search = '';

  ngOnInit(): void {
    void this.load();
  }

  initials(value: any): string {
    return initials(value);
  }

  activeCount(): number {
    return this.salespeople().filter((person) => person.isActive !== false).length;
  }

  applySearch(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const salespeople = await firstValueFrom(this.crm.getSalespeople(this.search || undefined));
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  private async run(action: () => Promise<any>): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(this.i18n.t('crm.success'));
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  editSalesperson(sp: any): void {
    this.editingSalespersonId = sp.id;
    this.salespersonCode = sp.code ?? '';
    this.salespersonName = sp.displayName ?? '';
    this.salespersonUserId = sp.userId ?? '';
  }

  cancelEdit(): void {
    this.editingSalespersonId = '';
    this.salespersonCode = '';
    this.salespersonName = '';
    this.salespersonUserId = '';
  }

  deleteSalesperson(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminSalesperson(id)));
  }

  addSalesperson(): Promise<void> {
    const body = {
      code: this.salespersonCode,
      displayName: this.salespersonName,
      userId: this.salespersonUserId || undefined,
      isActive: true,
    };
    return this.run(async () => {
      const result = this.editingSalespersonId
        ? await firstValueFrom(this.crm.putAdminSalesperson(this.editingSalespersonId, body))
        : await firstValueFrom(this.crm.postAdminSalesperson(body));
      this.cancelEdit();
      return result;
    });
  }
}
