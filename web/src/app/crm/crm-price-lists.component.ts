import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-price-lists',
  imports: [FormsModule],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.priceListList') }}</span
          >
          <h1>{{ i18n.t('crm.priceListList') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.priceListsSubtitle') }}</p>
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
      <section class="crm-metric-grid" aria-label="Price list metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.priceListList') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">L</span>
          </div>
          <div class="crm-metric-value">{{ priceLists().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.records') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.priceListItemList') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">৳</span>
          </div>
          <div class="crm-metric-value">{{ items().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.records') }}</p>
        </article>
      </section>
      <div class="crm-pill-line">
        <div class="crm-segmented" role="tablist" aria-label="Price list views">
          <button
            type="button"
            role="tab"
            [class.active]="activeTab() === 'lists'"
            [attr.aria-selected]="activeTab() === 'lists'"
            (click)="switchTab('lists')"
          >
            {{ i18n.t('crm.priceListsTab') }} ({{ priceLists().length }})
          </button>
          <button
            type="button"
            role="tab"
            [class.active]="activeTab() === 'items'"
            [attr.aria-selected]="activeTab() === 'items'"
            (click)="switchTab('items')"
          >
            {{ i18n.t('crm.priceItemsTab') }} ({{ items().length }})
          </button>
        </div>
      </div>
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }
      @if (activeTab() === 'lists') {
        <section class="crm-grid-2">
          <div class="crm-card crm-table-card">
            <div class="crm-card-head">
              <div>
                <h2 class="crm-card-title">{{ i18n.t('crm.priceListList') }}</h2>
                <p class="crm-card-subtitle">
                  {{ priceLists().length }} · {{ i18n.t('crm.records') }}
                </p>
              </div>
            </div>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ i18n.t('crm.code') }}</th>
                    <th>{{ i18n.t('crm.name') }}</th>
                    <th>{{ i18n.t('crm.settingsCurrency') }}</th>
                    <th>{{ i18n.t('crm.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (l of priceLists(); track l.id) {
                    <tr>
                      <td>
                        <span class="crm-badge crm-badge-neutral">{{ l.code }}</span>
                      </td>
                      <td>{{ l.name }}</td>
                      <td>{{ l.currency }}</td>
                      <td>
                        <div class="crm-table-actions">
                          <button type="button" class="secondary" (click)="editPriceList(l)">
                            {{ i18n.t('crm.edit') }}
                          </button>
                          <button type="button" class="danger" (click)="deletePriceList(l.id)">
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
                          <p class="crm-empty-hint">{{ i18n.t('crm.addPriceListHint') }}</p>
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
                <h2 class="crm-card-title">{{ i18n.t('crm.priceListList') }}</h2>
                <p class="crm-card-subtitle">{{ i18n.t('crm.addPriceListHint') }}</p>
              </div>
            </div>
            <form (ngSubmit)="addPriceList()" class="crm-form-panel">
              <div class="form-grid">
                <label
                  >{{ i18n.t('crm.priceListCode') }}
                  <input name="priceListCode" [(ngModel)]="priceListCode" required
                /></label>
                <label
                  >{{ i18n.t('crm.priceListName') }}
                  <input name="priceListName" [(ngModel)]="priceListName" required
                /></label>
              </div>
              <div class="crm-form-actions">
                <button type="submit">
                  {{ editingPriceListId ? i18n.t('crm.update') : i18n.t('crm.addPriceList') }}
                </button>
                @if (editingPriceListId) {
                  <button type="button" class="secondary" (click)="cancelPriceListEdit()">
                    {{ i18n.t('crm.cancelEdit') }}
                  </button>
                }
              </div>
            </form>
          </section>
        </section>
      } @else {
        <section class="crm-grid-2">
          <div class="crm-card crm-table-card">
            <div class="crm-card-head">
              <div>
                <h2 class="crm-card-title">{{ i18n.t('crm.priceListItemList') }}</h2>
                <p class="crm-card-subtitle">{{ items().length }} · {{ i18n.t('crm.records') }}</p>
              </div>
            </div>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ i18n.t('crm.priceList') }}</th>
                    <th>{{ i18n.t('crm.product') }}</th>
                    <th>{{ i18n.t('crm.versionField') }}</th>
                    <th>{{ i18n.t('crm.unitPriceField') }}</th>
                    <th>{{ i18n.t('crm.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (i of items(); track i.id) {
                    <tr>
                      <td>{{ i.priceListCode }}</td>
                      <td>{{ i.productCode }} — {{ i.productName }}</td>
                      <td>{{ i.version }}</td>
                      <td class="crm-amount">{{ formatLakh(i.unitPrice) }}</td>
                      <td>
                        <button type="button" class="danger" (click)="deletePriceListItem(i.id)">
                          {{ i18n.t('crm.delete') }}
                        </button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="5">
                        <div class="crm-empty">
                          <span class="crm-empty-icon" aria-hidden="true">◎</span>
                          <p class="crm-empty-title">{{ i18n.t('crm.noRecords') }}</p>
                          <p class="crm-empty-hint">{{ i18n.t('crm.addPriceListItemHint') }}</p>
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
                <h2 class="crm-card-title">{{ i18n.t('crm.addPriceListItem') }}</h2>
                <p class="crm-card-subtitle">{{ i18n.t('crm.addPriceListItemHint') }}</p>
              </div>
            </div>
            <form (ngSubmit)="addPriceListItem()" class="crm-form-panel">
              <div class="form-grid">
                <label
                  >{{ i18n.t('crm.priceList') }}
                  <select name="itemPriceListId" [(ngModel)]="itemPriceListId">
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (l of priceLists(); track l.id) {
                      <option [value]="l.id">{{ l.code }} — {{ l.name }}</option>
                    }
                  </select>
                </label>
                <label
                  >{{ i18n.t('crm.product') }}
                  <select name="itemProductId" [(ngModel)]="itemProductId">
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (p of products(); track p.id) {
                      <option [value]="p.id">{{ p.code }} — {{ p.name }}</option>
                    }
                  </select>
                </label>
                <label
                  >{{ i18n.t('crm.versionField') }}
                  <input name="itemVersion" type="number" min="1" [(ngModel)]="itemVersion" />
                </label>
                <label
                  >{{ i18n.t('crm.unitPriceField') }}
                  <input
                    name="itemUnitPrice"
                    type="number"
                    min="0"
                    step="0.01"
                    [(ngModel)]="itemUnitPrice"
                /></label>
              </div>
              <div class="crm-form-actions">
                <button type="submit">{{ i18n.t('crm.addPriceListItem') }}</button>
              </div>
            </form>
          </section>
        </section>
      }
    </div>
  `,
})
export class CrmPriceListsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly priceLists = signal<any[]>([]);
  readonly items = signal<any[]>([]);
  readonly products = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly activeTab = signal<'lists' | 'items'>('lists');
  priceListCode = '';
  priceListName = '';
  editingPriceListId = '';
  itemPriceListId = '';
  itemProductId = '';
  itemVersion: number | null = 1;
  itemUnitPrice: number | null = 0;

  ngOnInit(): void {
    void this.load();
  }

  switchTab(tab: 'lists' | 'items'): void {
    this.activeTab.set(tab);
  }

  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const [priceLists, items, products] = await Promise.all([
        firstValueFrom(this.crm.getPriceLists()),
        firstValueFrom(this.crm.getPriceListItems()),
        firstValueFrom(this.crm.getProducts()),
      ]);
      this.priceLists.set(Array.isArray(priceLists) ? priceLists : []);
      this.items.set(Array.isArray(items) ? items : []);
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

  editPriceList(priceList: any): void {
    this.editingPriceListId = priceList.id;
    this.priceListCode = priceList.code ?? '';
    this.priceListName = priceList.name ?? '';
  }

  cancelPriceListEdit(): void {
    this.editingPriceListId = '';
    this.priceListCode = '';
    this.priceListName = '';
  }

  deletePriceList(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminPriceList(id)));
  }

  addPriceList(): Promise<void> {
    const body = {
      code: this.priceListCode,
      name: this.priceListName,
      currency: 'BDT',
      isActive: true,
    };
    return this.run(async () => {
      const result = this.editingPriceListId
        ? await firstValueFrom(this.crm.putAdminPriceList(this.editingPriceListId, body))
        : await firstValueFrom(this.crm.postAdminPriceList(body));
      this.cancelPriceListEdit();
      return result;
    });
  }

  addPriceListItem(): Promise<void> {
    return this.run(() =>
      firstValueFrom(
        this.crm.postAdminPriceListItem({
          priceListId: this.itemPriceListId,
          productId: this.itemProductId,
          version: this.itemVersion,
          unitPrice: this.itemUnitPrice,
          isActive: true,
        }),
      ),
    );
  }

  deletePriceListItem(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.deleteAdminPriceListItem(id)));
  }
}
