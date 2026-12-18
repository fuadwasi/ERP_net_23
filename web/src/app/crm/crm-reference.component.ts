import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { BulkService } from '../proxy/api/bulk.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-reference',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('crm.reference') }}</h1>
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
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }

      <section class="card">
        <h2>{{ i18n.t('crm.customerList') }}</h2>
        <form (ngSubmit)="addCustomer()" class="form-grid">
          <label
            >{{ i18n.t('crm.customerCode')
            }}<input name="customerCode" [(ngModel)]="customerCode" required
          /></label>
          <label
            >{{ i18n.t('crm.customerName')
            }}<input name="customerName" [(ngModel)]="customerName" required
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
          <div>
            <button type="submit">{{ i18n.t('crm.addCustomer') }}</button>
          </div>
        </form>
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
                  <td>{{ c.code }}</td>
                  <td>{{ c.name }}</td>
                  <td>{{ c.city }}</td>
                  <td>{{ c.isActive ? i18n.t('crm.active') : i18n.t('crm.inactive') }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editCustomer(c)">
                      {{ i18n.t('crm.edit') }}
                    </button>
                    <button type="button" class="danger" (click)="deleteCustomer(c.id)">
                      {{ i18n.t('crm.delete') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.productList') }}</h2>
        <form (ngSubmit)="addProduct()" class="form-grid">
          <label
            >{{ i18n.t('crm.productCode')
            }}<input name="productCode" [(ngModel)]="productCode" required
          /></label>
          <label
            >{{ i18n.t('crm.productName')
            }}<input name="productName" [(ngModel)]="productName" required
          /></label>
          <div>
            <button type="submit">{{ i18n.t('crm.addProduct') }}</button>
          </div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ i18n.t('crm.code') }}</th>
                <th>{{ i18n.t('crm.name') }}</th>
                <th>{{ i18n.t('crm.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (p of products(); track p.id) {
                <tr>
                  <td>{{ p.code }}</td>
                  <td>{{ p.name }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editProduct(p)">
                      {{ i18n.t('crm.edit') }}
                    </button>
                    <button type="button" class="danger" (click)="deleteProduct(p.id)">
                      {{ i18n.t('crm.delete') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.priceListList') }}</h2>
        <form (ngSubmit)="addPriceList()" class="form-grid">
          <label
            >{{ i18n.t('crm.priceListCode')
            }}<input name="priceListCode" [(ngModel)]="priceListCode" required
          /></label>
          <label
            >{{ i18n.t('crm.priceListName')
            }}<input name="priceListName" [(ngModel)]="priceListName" required
          /></label>
          <div>
            <button type="submit">{{ i18n.t('crm.addPriceList') }}</button>
          </div>
        </form>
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
                  <td>{{ l.code }}</td>
                  <td>{{ l.name }}</td>
                  <td>{{ l.currency }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editPriceList(l)">
                      {{ i18n.t('crm.edit') }}
                    </button>
                    <button type="button" class="danger" (click)="deletePriceList(l.id)">
                      {{ i18n.t('crm.delete') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <h3>{{ i18n.t('crm.priceListItemList') }}</h3>
        <form (ngSubmit)="addPriceListItem()" class="form-grid">
          <label
            >{{ i18n.t('crm.priceList')
            }}<select name="itemPriceListId" [(ngModel)]="itemPriceListId">
              <option value="">{{ i18n.t('common.select') }}</option>
              @for (l of priceLists(); track l.id) {
                <option [value]="l.id">{{ l.code }}</option>
              }
            </select></label
          >
          <label
            >{{ i18n.t('crm.product')
            }}<select name="itemProductId" [(ngModel)]="itemProductId">
              <option value="">{{ i18n.t('common.select') }}</option>
              @for (p of products(); track p.id) {
                <option [value]="p.id">{{ p.code }} - {{ p.name }}</option>
              }
            </select></label
          >
          <label
            >{{ i18n.t('crm.versionField')
            }}<input name="itemVersion" type="number" min="1" [(ngModel)]="itemVersion"
          /></label>
          <label
            >{{ i18n.t('crm.unitPriceField')
            }}<input name="itemUnitPrice" type="number" min="0" [(ngModel)]="itemUnitPrice"
          /></label>
          <div>
            <button type="submit">{{ i18n.t('crm.addPriceListItem') }}</button>
          </div>
        </form>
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
                  <td>{{ i.productCode }} - {{ i.productName }}</td>
                  <td>{{ i.version }}</td>
                  <td>{{ formatLakh(i.unitPrice) }}</td>
                  <td class="actions">
                    <button type="button" class="danger" (click)="deletePriceListItem(i.id)">
                      {{ i18n.t('crm.delete') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.salespersonList') }}</h2>
        <form (ngSubmit)="addSalesperson()" class="form-grid">
          <label
            >{{ i18n.t('crm.salespersonCode')
            }}<input name="salespersonCode" [(ngModel)]="salespersonCode" required
          /></label>
          <label
            >{{ i18n.t('crm.displayName')
            }}<input name="salespersonName" [(ngModel)]="salespersonName" required
          /></label>
          <label
            >{{ i18n.t('crm.userId')
            }}<input name="salespersonUserId" [(ngModel)]="salespersonUserId"
          /></label>
          <div>
            <button type="submit">{{ i18n.t('crm.addSalesperson') }}</button>
          </div>
        </form>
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
                  <td>{{ s.code }}</td>
                  <td>{{ s.displayName }}</td>
                  <td>{{ s.isActive ? i18n.t('crm.active') : i18n.t('crm.inactive') }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="editSalesperson(s)">
                      {{ i18n.t('crm.edit') }}
                    </button>
                    <button type="button" class="danger" (click)="deleteSalesperson(s.id)">
                      {{ i18n.t('crm.delete') }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.settings') }}</h2>
        <form (ngSubmit)="saveSettings()" class="form-grid">
          <label
            >{{ i18n.t('crm.settingsThreshold')
            }}<input name="threshold" type="number" min="0" [(ngModel)]="threshold"
          /></label>
          <label
            >{{ i18n.t('crm.settingsValidity')
            }}<input name="validityDays" type="number" min="1" [(ngModel)]="validityDays"
          /></label>
          <label
            >{{ i18n.t('crm.settingsExpiringDays')
            }}<input name="expiringSoonDays" type="number" min="1" [(ngModel)]="expiringSoonDays"
          /></label>
          <label
            >{{ i18n.t('crm.settingsLifetimeDays')
            }}<input name="idempotencyDays" type="number" min="1" [(ngModel)]="idempotencyDays"
          /></label>
          <label
            >{{ i18n.t('crm.settingsTerms') }}<input name="pdfTermsText" [(ngModel)]="pdfTermsText"
          /></label>
          <label class="check"
            ><input name="allowSelfApproval" type="checkbox" [(ngModel)]="allowSelfApproval" />
            {{ i18n.t('crm.settingsSelfApproval') }}</label
          >
          <div>
            <button type="submit">{{ i18n.t('crm.saveSettings') }}</button>
          </div>
        </form>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.demoData') }}</h2>
        <div class="form-grid">
          <label
            >{{ i18n.t('crm.demoProfile') }}
            <select name="demoProfile" [(ngModel)]="demoProfile">
              <option value="AcmeScenario">AcmeScenario</option>
              <option value="BulkVolume">BulkVolume</option>
              <option value="Both">Both</option>
            </select>
          </label>
          <div>
            <button type="button" (click)="seedDemo()">{{ i18n.t('crm.seedDemo') }}</button>
          </div>
        </div>
      </section>

      <section class="card">
        <h2>{{ i18n.t('crm.bulkImport') }}</h2>
        <div class="form-grid">
          <label
            >{{ i18n.t('crm.importType') }}
            <select name="crmImportType" [(ngModel)]="importType">
              <option value="crm-customers">crm-customers</option>
              <option value="crm-products">crm-products</option>
              <option value="crm-price-list-items">crm-price-list-items</option>
              <option value="crm-salespeople">crm-salespeople</option>
            </select>
          </label>
          <label
            >{{ i18n.t('crm.file')
            }}<input name="crmImportFile" type="file" (change)="onImportFileSelected($event)"
          /></label>
          <label
            >{{ i18n.t('crm.idempotencyKey')
            }}<input name="crmImportKey" [(ngModel)]="importIdempotencyKey"
          /></label>
          <label class="check"
            ><input name="crmImportDryRun" type="checkbox" [(ngModel)]="importDryRun" />
            {{ i18n.t('crm.dryRun') }}</label
          >
          <div>
            <button type="button" (click)="runImport()">{{ i18n.t('crm.import') }}</button>
          </div>
        </div>
        <p class="muted">{{ importResult }}</p>
      </section>
    </div>
  `,
})
export class CrmReferenceComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly bulk = inject(BulkService);
  readonly customers = signal<any[]>([]);
  readonly products = signal<any[]>([]);
  readonly priceLists = signal<any[]>([]);
  readonly items = signal<any[]>([]);
  readonly salespeople = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  customerCode = '';
  customerName = '';
  customerEmail = '';
  customerPhone = '';
  customerCity = '';
  productCode = '';
  productName = '';
  priceListCode = '';
  priceListName = '';
  itemPriceListId = '';
  itemProductId = '';
  itemVersion: number | null = 1;
  itemUnitPrice: number | null = 0;
  salespersonCode = '';
  salespersonName = '';
  salespersonUserId = '';
  threshold: number | null = 100000;
  validityDays: number | null = 15;
  expiringSoonDays: number | null = 3;
  idempotencyDays: number | null = 30;
  pdfTermsText = '';
  allowSelfApproval = false;
  demoProfile = 'AcmeScenario';
  editingCustomerId = '';
  editingProductId = '';
  editingPriceListId = '';
  editingSalespersonId = '';
  importType = 'crm-customers';
  importDryRun = true;
  importIdempotencyKey = '';
  importResult = '';
  importFile: File | null = null;

  ngOnInit(): void {
    void this.load();
  }
  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }
  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const [customers, products, priceLists, items, salespeople, settings] = await Promise.all([
        firstValueFrom(this.crm.getCustomers()),
        firstValueFrom(this.crm.getProducts()),
        firstValueFrom(this.crm.getPriceLists()),
        firstValueFrom(this.crm.getPriceListItems()),
        firstValueFrom(this.crm.getSalespeople()),
        firstValueFrom(this.crm.getSettings()).catch(() => null),
      ]);
      this.customers.set(Array.isArray(customers) ? customers : []);
      this.products.set(Array.isArray(products) ? products : []);
      this.priceLists.set(Array.isArray(priceLists) ? priceLists : []);
      this.items.set(Array.isArray(items) ? items : []);
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
      if (settings) {
        this.threshold = Number(settings.approvalThreshold ?? 100000);
        this.validityDays = Number(settings.validityDays ?? 15);
        this.expiringSoonDays = Number(settings.expiringSoonDays ?? 3);
        this.idempotencyDays = Number(settings.idempotencyLifetimeDays ?? 30);
        this.pdfTermsText = settings.pdfTermsText ?? '';
        this.allowSelfApproval = !!settings.allowSelfApprovalForSoleDirector;
      }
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

  editCustomer(c: any): void {
    this.editingCustomerId = c.id;
    this.customerCode = c.code;
    this.customerName = c.name;
    this.customerEmail = c.email ?? '';
    this.customerPhone = c.phone ?? '';
    this.customerCity = c.city ?? '';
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
      isActive: true,
    };
    return this.run(async () => {
      const result = this.editingCustomerId
        ? await firstValueFrom(this.crm.putAdminCustomer(this.editingCustomerId, body))
        : await firstValueFrom(this.crm.postAdminCustomer(body));
      this.editingCustomerId = '';
      return result;
    });
  }
  editProduct(p: any): void {
    this.editingProductId = p.id;
    this.productCode = p.code;
    this.productName = p.name;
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
      this.editingProductId = '';
      return result;
    });
  }
  editPriceList(l: any): void {
    this.editingPriceListId = l.id;
    this.priceListCode = l.code;
    this.priceListName = l.name;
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
      this.editingPriceListId = '';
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
  editSalesperson(sp: any): void {
    this.editingSalespersonId = sp.id;
    this.salespersonCode = sp.code;
    this.salespersonName = sp.displayName;
    this.salespersonUserId = sp.userId ?? '';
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
      this.editingSalespersonId = '';
      return result;
    });
  }
  onImportFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.importFile = input.files && input.files.length ? input.files[0] : null;
  }
  async runImport(): Promise<void> {
    this.error.set('');
    this.message.set('');
    if (!this.importFile) {
      this.error.set(this.i18n.t('crm.file'));
      return;
    }
    try {
      const form = new FormData();
      form.append('importType', this.importType);
      form.append('mode', 'PartialSuccess');
      form.append('dryRun', String(this.importDryRun));
      form.append('locale', this.i18n.locale());
      form.append('idempotencyKey', this.importIdempotencyKey || String(Date.now()));
      form.append('file', this.importFile, this.importFile.name);
      const result: any = await firstValueFrom(this.bulk.postImports(form));
      this.importResult = JSON.stringify(result);
      this.message.set(this.i18n.t('crm.success'));
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
  saveSettings(): Promise<void> {
    return this.run(() =>
      firstValueFrom(
        this.crm.putSettings({
          approvalThreshold: this.threshold,
          validityDays: this.validityDays,
          expiringSoonDays: this.expiringSoonDays,
          idempotencyLifetimeDays: this.idempotencyDays,
          pdfTermsText: this.pdfTermsText,
          allowSelfApprovalForSoleDirector: this.allowSelfApproval,
          defaultCurrency: 'BDT',
          dealStages: 'Open,Won,Lost',
          cancelReasons: 'AcceptedOtherVersion,DiscardedDraft,DealLost',
          timeZone: 'Asia/Dhaka',
        }),
      ),
    );
  }
  seedDemo(): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.postDemoData(this.demoProfile, false)));
  }
}
