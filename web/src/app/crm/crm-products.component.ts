import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage } from './crm-format';

@Component({
  selector: 'app-crm-products',
  imports: [FormsModule],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.productList') }}</span
          >
          <h1>{{ i18n.t('crm.productList') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.productsSubtitle') }}</p>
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
      <section class="crm-metric-grid" aria-label="Product metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.productList') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">P</span>
          </div>
          <div class="crm-metric-value">{{ products().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.records') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.active') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">✓</span>
          </div>
          <div class="crm-metric-value">{{ activeCount() }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.productList') }}</p>
        </article>
      </section>
      <section class="crm-card crm-toolbar">
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label
            >{{ i18n.t('crm.search') }}
            <input
              name="productSearch"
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
              <h2 class="crm-card-title">{{ i18n.t('crm.productList') }}</h2>
              <p class="crm-card-subtitle">{{ products().length }} · {{ i18n.t('crm.records') }}</p>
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
                  <th>{{ i18n.t('crm.status') }}</th>
                  <th>{{ i18n.t('crm.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (p of products(); track p.id) {
                  <tr>
                    <td>
                      <span class="crm-badge crm-badge-neutral">{{ p.code }}</span>
                    </td>
                    <td>
                      <div class="crm-entity">
                        <span class="crm-avatar" aria-hidden="true">P</span>
                        <div class="crm-entity-text">
                          <span class="crm-entity-name">{{ p.name }}</span>
                        </div>
                      </div>
                    </td>
                    <td>
                      <span class="crm-badge crm-badge-{{ p.isActive ? 'success' : 'danger' }}">
                        {{ p.isActive ? i18n.t('crm.active') : i18n.t('crm.inactive') }}
                      </span>
                    </td>
                    <td>
                      <div class="crm-table-actions">
                        <button type="button" class="secondary" (click)="editProduct(p)">
                          {{ i18n.t('crm.edit') }}
                        </button>
                        <button type="button" class="danger" (click)="deleteProduct(p.id)">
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
                        <p class="crm-empty-hint">{{ i18n.t('crm.addProductHint') }}</p>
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
                {{ editingProductId ? i18n.t('crm.editProduct') : i18n.t('crm.productList') }}
              </h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.addProductHint') }}</p>
            </div>
          </div>
          <form (ngSubmit)="addProduct()" class="crm-form-panel">
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.productCode') }}
                <input name="productCode" [(ngModel)]="productCode" required
              /></label>
              <label
                >{{ i18n.t('crm.productName') }}
                <input name="productName" [(ngModel)]="productName" required
              /></label>
            </div>
            <div class="crm-form-actions">
              <button type="submit">
                {{ editingProductId ? i18n.t('crm.update') : i18n.t('crm.addProduct') }}
              </button>
              @if (editingProductId) {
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
export class CrmProductsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly products = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  productCode = '';
  productName = '';
  editingProductId = '';
  search = '';

  ngOnInit(): void {
    void this.load();
  }

  activeCount(): number {
    return this.products().filter((product) => product.isActive !== false).length;
  }

  applySearch(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const products = await firstValueFrom(this.crm.getProducts(this.search || undefined));
      this.products.set(Array.isArray(products) ? products : []);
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

  editProduct(product: any): void {
    this.editingProductId = product.id;
    this.productCode = product.code ?? '';
    this.productName = product.name ?? '';
  }

  cancelEdit(): void {
    this.editingProductId = '';
    this.productCode = '';
    this.productName = '';
  }

  deleteProduct(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminProduct(id)));
  }

  addProduct(): Promise<void> {
    const body = { code: this.productCode, name: this.productName, isActive: true };
    return this.run(async () => {
      const result = this.editingProductId
        ? await firstValueFrom(this.crm.putAdminProduct(this.editingProductId, body))
        : await firstValueFrom(this.crm.postAdminProduct(body));
      this.cancelEdit();
      return result;
    });
  }
}
