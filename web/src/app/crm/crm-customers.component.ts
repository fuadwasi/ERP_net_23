import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, initials } from './crm-format';

@Component({
  selector: 'app-crm-customers',
  imports: [FormsModule],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.customerList') }}</span
          >
          <h1>{{ i18n.t('crm.customerList') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.customersSubtitle') }}</p>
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
      <section class="crm-metric-grid" aria-label="Customer metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.customerList') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">C</span>
          </div>
          <div class="crm-metric-value">{{ customers().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.records') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.active') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">✓</span>
          </div>
          <div class="crm-metric-value">{{ activeCount() }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.customerList') }}</p>
        </article>
      </section>
      <section class="crm-card crm-toolbar">
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label
            >{{ i18n.t('crm.search') }}
            <input
              name="customerSearch"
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
              <h2 class="crm-card-title">{{ i18n.t('crm.customerList') }}</h2>
              <p class="crm-card-subtitle">
                {{ customers().length }} · {{ i18n.t('crm.records') }}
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
                  <th>{{ i18n.t('crm.name') }}</th>
                  <th>{{ i18n.t('crm.city') }}</th>
                  <th>{{ i18n.t('crm.active') }}</th>
                  <th>{{ i18n.t('crm.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (c of customers(); track c.id) {
                  <tr>
                    <td>
                      <span class="crm-badge crm-badge-neutral">{{ c.code }}</span>
                    </td>
                    <td>
                      <div class="crm-entity">
                        <span class="crm-avatar" aria-hidden="true">{{ initials(c.name) }}</span>
                        <div class="crm-entity-text">
                          <span class="crm-entity-name">{{ c.name }}</span>
                          <span class="crm-entity-sub">{{ c.email || c.phone || '-' }}</span>
                        </div>
                      </div>
                    </td>
                    <td>{{ c.city || '-' }}</td>
                    <td>
                      <span class="crm-badge crm-badge-{{ c.isActive ? 'success' : 'danger' }}">
                        {{ c.isActive ? i18n.t('crm.active') : i18n.t('crm.inactive') }}
                      </span>
                    </td>
                    <td>
                      <div class="crm-table-actions">
                        <button type="button" class="secondary" (click)="editCustomer(c)">
                          {{ i18n.t('crm.edit') }}
                        </button>
                        <button type="button" class="danger" (click)="deleteCustomer(c.id)">
                          {{ i18n.t('crm.delete') }}
                        </button>
                      </div>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5">
                      <div class="crm-empty">
                        <span class="crm-empty-icon" aria-hidden="true">◎</span>
                        <p class="crm-empty-title">{{ i18n.t('crm.noRecords') }}</p>
                        <p class="crm-empty-hint">{{ i18n.t('crm.addCustomerHint') }}</p>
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
                {{ editingCustomerId ? i18n.t('crm.editCustomer') : i18n.t('crm.customerList') }}
              </h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.addCustomerHint') }}</p>
            </div>
          </div>
          <form (ngSubmit)="addCustomer()" class="crm-form-panel">
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.customerCode') }}
                <input name="customerCode" [(ngModel)]="customerCode" required
              /></label>
              <label
                >{{ i18n.t('crm.customerName') }}
                <input name="customerName" [(ngModel)]="customerName" required
              /></label>
              <label
                >{{ i18n.t('crm.email') }}<input name="customerEmail" [(ngModel)]="customerEmail"
              /></label>
              <label
                >{{ i18n.t('crm.phone') }}<input name="customerPhone" [(ngModel)]="customerPhone"
              /></label>
              <label
                >{{ i18n.t('crm.city') }}<input name="customerCity" [(ngModel)]="customerCity"
              /></label>
              <label
                >{{ i18n.t('crm.address') }}
                <input name="customerAddress" [(ngModel)]="customerAddress"
              /></label>
            </div>
            <div class="crm-form-actions">
              <button type="submit">
                {{ editingCustomerId ? i18n.t('crm.update') : i18n.t('crm.addCustomer') }}
              </button>
              @if (editingCustomerId) {
                <button type="button" class="secondary" (click)="cancelEdit()">
                  {{ i18n.t('crm.cancelEdit') }}
                </button>
              }
            </div>
          </form>
          @if (editingCustomerId) {
            <p class="crm-field-hint" style="margin-top: 0.6rem">{{ formatDate(editingStamp) }}</p>
          }
        </section>
      </section>
    </div>
  `,
})
export class CrmCustomersComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly customers = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  customerCode = '';
  customerName = '';
  customerEmail = '';
  customerPhone = '';
  customerCity = '';
  customerAddress = '';
  editingCustomerId = '';
  editingStamp = '';
  search = '';

  ngOnInit(): void {
    void this.load();
  }

  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  initials(value: any): string {
    return initials(value);
  }

  activeCount(): number {
    return this.customers().filter((customer) => customer.isActive).length;
  }

  applySearch(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const customers = await firstValueFrom(this.crm.getCustomers(this.search || undefined));
      this.customers.set(Array.isArray(customers) ? customers : []);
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

  editCustomer(customer: any): void {
    this.editingCustomerId = customer.id;
    this.editingStamp = customer.updatedAtUtc ?? '';
    this.customerCode = customer.code ?? '';
    this.customerName = customer.name ?? '';
    this.customerEmail = customer.email ?? '';
    this.customerPhone = customer.phone ?? '';
    this.customerCity = customer.city ?? '';
    this.customerAddress = customer.address ?? '';
  }

  cancelEdit(): void {
    this.editingCustomerId = '';
    this.editingStamp = '';
    this.customerCode = '';
    this.customerName = '';
    this.customerEmail = '';
    this.customerPhone = '';
    this.customerCity = '';
    this.customerAddress = '';
  }

  deleteCustomer(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminCustomer(id)));
  }

  addCustomer(): Promise<void> {
    const body = {
      code: this.customerCode,
      name: this.customerName,
      email: this.customerEmail || undefined,
      phone: this.customerPhone || undefined,
      city: this.customerCity || undefined,
      address: this.customerAddress || undefined,
      isActive: true,
    };
    return this.run(async () => {
      const result = this.editingCustomerId
        ? await firstValueFrom(this.crm.putAdminCustomer(this.editingCustomerId, body))
        : await firstValueFrom(this.crm.postAdminCustomer(body));
      this.cancelEdit();
      return result;
    });
  }
}
