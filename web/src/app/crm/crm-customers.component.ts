import { Component, HostListener, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, initials } from './crm-format';

@Component({
  selector: 'app-crm-customers',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/reference">{{ i18n.t('crm.reference') }}</a>
            <span aria-hidden="true">/</span>
            <span>{{ i18n.t('crm.customerList') }}</span>
          </nav>
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.customerList') }}</span
          >
          <h1>{{ i18n.t('crm.customerList') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.customersSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <button type="button" (click)="openCreateCustomer()">
            {{ i18n.t('crm.addCustomer') }}
          </button>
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
      <section class="crm-card crm-table-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.customerList') }}</h2>
            <p class="crm-card-subtitle">{{ customers().length }} · {{ i18n.t('crm.records') }}</p>
          </div>
        </div>
        @if (loading()) {
          <p class="muted">{{ i18n.t('crm.loading') }}</p>
        }
        <div class="table-wrap">
          <table class="crm-customers-table">
            <thead>
              <tr>
                <th>{{ i18n.t('crm.code') }}</th>
                <th>{{ i18n.t('crm.name') }}</th>
                <th>{{ i18n.t('crm.city') }}</th>
                <th>{{ i18n.t('crm.status') }}</th>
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
                      <button
                        type="button"
                        class="secondary"
                        (click)="toggleCustomerStatus(c)"
                        [attr.aria-label]="statusActionLabel(c) + ' ' + c.name"
                      >
                        {{ statusActionLabel(c) }}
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
      </section>

      @if (formOpen()) {
        <div class="modal-backdrop" (click)="closeCustomerModal()">
          <section
            class="modal-card crm-modal-card"
            role="dialog"
            aria-modal="true"
            aria-labelledby="customer-modal-title"
            (click)="$event.stopPropagation()"
          >
            <div class="modal-header">
              <div>
                <span class="crm-eyebrow">{{ i18n.t('crm.reference') }}</span>
                <h2 id="customer-modal-title">
                  {{ editingCustomerId ? i18n.t('crm.editCustomer') : i18n.t('crm.addCustomer') }}
                </h2>
              </div>
              <button
                type="button"
                class="ghost"
                (click)="closeCustomerModal()"
                [attr.aria-label]="i18n.t('crm.close')"
              >
                &times;
              </button>
            </div>
            <p class="crm-card-subtitle">{{ i18n.t('crm.addCustomerHint') }}</p>
            <form (ngSubmit)="addCustomer()" class="crm-form-panel crm-modal-form">
              <div class="form-grid">
                <label
                  >{{ i18n.t('crm.customerCode') }}
                  <input
                    name="customerCode"
                    [(ngModel)]="customerCode"
                    required
                    autocomplete="off"
                    autofocus
                /></label>
                <label
                  >{{ i18n.t('crm.customerName') }}
                  <input name="customerName" [(ngModel)]="customerName" required
                /></label>
                <label
                  >{{ i18n.t('crm.contactName') }}
                  <input name="customerContactName" [(ngModel)]="customerContactName"
                /></label>
                <label
                  >{{ i18n.t('crm.email') }}
                  <input name="customerEmail" type="email" [(ngModel)]="customerEmail"
                /></label>
                <label
                  >{{ i18n.t('crm.phone') }}
                  <input name="customerPhone" [(ngModel)]="customerPhone"
                /></label>
                <label
                  >{{ i18n.t('crm.city') }} <input name="customerCity" [(ngModel)]="customerCity"
                /></label>
                <label class="crm-span-2"
                  >{{ i18n.t('crm.address') }}
                  <input name="customerAddress" [(ngModel)]="customerAddress"
                /></label>
                <label class="check crm-span-2">
                  <input name="customerActive" type="checkbox" [(ngModel)]="customerActive" />
                  {{ i18n.t('crm.active') }}
                </label>
              </div>
              <div class="crm-modal-actions">
                <button type="button" class="secondary" (click)="closeCustomerModal()">
                  {{ i18n.t('crm.cancel') }}
                </button>
                <button type="submit" [disabled]="saving()">
                  {{ i18n.t('crm.saveCustomer') }}
                </button>
              </div>
            </form>
          </section>
        </div>
      }
    </div>
  `,
})
export class CrmCustomersComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly customers = signal<any[]>([]);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly formOpen = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  customerCode = '';
  customerName = '';
  customerContactName = '';
  customerEmail = '';
  customerPhone = '';
  customerCity = '';
  customerAddress = '';
  customerActive = true;
  editingCustomerId = '';
  editingStamp = '';
  search = '';

  ngOnInit(): void {
    void this.load();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.formOpen()) this.cancelEdit();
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

  statusActionLabel(customer: any): string {
    return customer.isActive ? this.i18n.t('crm.deactivate') : this.i18n.t('crm.activate');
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

  openCreateCustomer(): void {
    this.cancelEdit();
    this.formOpen.set(true);
  }

  editCustomer(customer: any): void {
    this.editingCustomerId = customer.id;
    this.editingStamp = customer.updatedAtUtc ?? '';
    this.customerCode = customer.code ?? '';
    this.customerName = customer.name ?? '';
    this.customerContactName = customer.contactName ?? '';
    this.customerEmail = customer.email ?? '';
    this.customerPhone = customer.phone ?? '';
    this.customerCity = customer.city ?? '';
    this.customerAddress = customer.address ?? '';
    this.customerActive = customer.isActive !== false;
    this.formOpen.set(true);
  }

  closeCustomerModal(): void {
    if (this.saving()) return;
    this.cancelEdit();
  }

  cancelEdit(): void {
    this.editingCustomerId = '';
    this.editingStamp = '';
    this.customerCode = '';
    this.customerName = '';
    this.customerContactName = '';
    this.customerEmail = '';
    this.customerPhone = '';
    this.customerCity = '';
    this.customerAddress = '';
    this.customerActive = true;
    this.formOpen.set(false);
  }

  deleteCustomer(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminCustomer(id)));
  }

  toggleCustomerStatus(customer: any): Promise<void> {
    const nextActive = !customer.isActive;
    const body = {
      code: customer.code,
      name: customer.name,
      contactName: customer.contactName ?? '',
      email: customer.email ?? '',
      phone: customer.phone ?? '',
      city: customer.city ?? '',
      address: customer.address ?? '',
      isActive: nextActive,
    };
    return this.run(() => firstValueFrom(this.crm.putAdminCustomer(customer.id, body)));
  }

  async addCustomer(): Promise<void> {
    if (this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    this.message.set('');
    const body = {
      code: this.customerCode,
      name: this.customerName,
      contactName: this.customerContactName || undefined,
      email: this.customerEmail || undefined,
      phone: this.customerPhone || undefined,
      city: this.customerCity || undefined,
      address: this.customerAddress || undefined,
      isActive: this.customerActive,
    };
    try {
      if (this.editingCustomerId) {
        await firstValueFrom(this.crm.putAdminCustomer(this.editingCustomerId, body));
      } else {
        await firstValueFrom(this.crm.postAdminCustomer(body));
      }
      this.message.set(this.i18n.t('crm.success'));
      this.cancelEdit();
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.saving.set(false);
    }
  }
}
