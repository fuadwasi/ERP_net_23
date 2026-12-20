import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage } from './crm-format';

@Component({
  selector: 'app-crm-reference-home',
  imports: [RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.referenceOverview') }}</span
          >
          <h1>{{ i18n.t('crm.reference') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.referenceSubtitle') }}</p>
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

      <section class="crm-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.referenceOverview') }}</h2>
            <p class="crm-card-subtitle">{{ i18n.t('crm.referenceOverviewHint') }}</p>
          </div>
          @if (loading()) {
            <span class="muted">{{ i18n.t('crm.loading') }}</span>
          }
        </div>
        <div class="crm-module-grid">
          @for (card of cards; track card.path) {
            <a class="crm-module-card" [routerLink]="card.path">
              <div class="crm-module-head">
                <span class="crm-module-icon" aria-hidden="true">{{ card.icon }}</span>
                <h3 class="crm-module-title">{{ i18n.t(card.titleKey) }}</h3>
              </div>
              <p class="crm-module-desc">{{ i18n.t(card.descKey) }}</p>
              <div class="crm-module-foot">
                <span>
                  @if (card.countKey) {
                    {{ counts()[card.countKey] ?? '—' }} {{ i18n.t('crm.records') }}
                  } @else {
                    {{ i18n.t('crm.workspace') }}
                  }
                </span>
                <span>{{ i18n.t('crm.manage') }} →</span>
              </div>
            </a>
          }
        </div>
      </section>
    </div>
  `,
})
export class CrmReferenceHomeComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly counts = signal<Record<string, number>>({});
  readonly cards = [
    {
      path: '/crm/reference/customers',
      titleKey: 'crm.customerList',
      descKey: 'crm.customersDesc',
      icon: 'C',
      countKey: 'customers',
    },
    {
      path: '/crm/reference/products',
      titleKey: 'crm.productList',
      descKey: 'crm.productsDesc',
      icon: 'P',
      countKey: 'products',
    },
    {
      path: '/crm/reference/price-lists',
      titleKey: 'crm.priceListList',
      descKey: 'crm.priceListsDesc',
      icon: '৳',
      countKey: 'priceLists',
    },
    {
      path: '/crm/reference/salespeople',
      titleKey: 'crm.salespersonList',
      descKey: 'crm.salespeopleDesc',
      icon: 'S',
      countKey: 'salespeople',
    },
    {
      path: '/crm/reference/import',
      titleKey: 'crm.importCardTitle',
      descKey: 'crm.importDesc',
      icon: '⇪',
      countKey: '',
    },
    {
      path: '/crm/reference/settings',
      titleKey: 'crm.settings',
      descKey: 'crm.settingsDesc',
      icon: '⚙',
      countKey: '',
    },
  ];

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const [customers, products, priceLists, salespeople] = await Promise.all([
        firstValueFrom(this.crm.getCustomers()).catch(() => []),
        firstValueFrom(this.crm.getProducts()).catch(() => []),
        firstValueFrom(this.crm.getPriceLists()).catch(() => []),
        firstValueFrom(this.crm.getSalespeople()).catch(() => []),
      ]);
      this.counts.set({
        customers: Array.isArray(customers) ? customers.length : 0,
        products: Array.isArray(products) ? products.length : 0,
        priceLists: Array.isArray(priceLists) ? priceLists.length : 0,
        salespeople: Array.isArray(salespeople) ? salespeople.length : 0,
      });
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
