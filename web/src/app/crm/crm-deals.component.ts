import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { PagerComponent } from '../pager.component';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-deals',
  imports: [FormsModule, RouterLink, PagerComponent],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('crm.deals') }}</h1>
        <div class="actions">
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
          <button type="button" (click)="showNew.set(!showNew())">
            {{ i18n.t('crm.newDeal') }}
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
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }

      @if (showNew()) {
        <section class="card">
          <h2>{{ i18n.t('crm.newDeal') }}</h2>
          <form (ngSubmit)="createDeal()" class="form-grid">
            <label
              >{{ i18n.t('crm.customer') }}
              <select name="customerId" [(ngModel)]="customerId" required>
                <option value="">{{ i18n.t('common.select') }}</option>
                @for (c of customers(); track c.id) {
                  <option [value]="c.id">{{ c.name }}</option>
                }
              </select>
            </label>
            <label
              >{{ i18n.t('crm.owner') }}
              <select name="ownerSalespersonId" [(ngModel)]="ownerSalespersonId">
                <option value="">{{ i18n.t('common.select') }}</option>
                @for (s of salespeople(); track s.id) {
                  <option [value]="s.id">{{ s.displayName }}</option>
                }
              </select>
            </label>
            <label
              >{{ i18n.t('crm.expectedAmount')
              }}<input
                name="expectedAmount"
                type="number"
                min="0"
                step="0.01"
                [(ngModel)]="expectedAmount"
                required
            /></label>
            <label>{{ i18n.t('crm.titleField') }}<input name="title" [(ngModel)]="title" /></label>
            <label
              >{{ i18n.t('crm.expectedCloseDate')
              }}<input name="expectedCloseDate" type="date" [(ngModel)]="expectedCloseDate"
            /></label>
            <label>{{ i18n.t('crm.notes') }}<input name="notes" [(ngModel)]="notes" /></label>
            <div>
              <button type="submit">{{ i18n.t('common.create') }}</button>
            </div>
          </form>
        </section>
      }

      <section class="card">
        <form (ngSubmit)="applyFilters()" class="form-grid">
          <label
            >{{ i18n.t('crm.search')
            }}<input
              name="search"
              [(ngModel)]="search"
              [placeholder]="i18n.t('crm.searchPlaceholder')"
          /></label>
          <label
            >{{ i18n.t('crm.stage') }}
            <select name="stage" [(ngModel)]="stage" (ngModelChange)="applyFilters()">
              <option value="">{{ i18n.t('common.select') }}</option>
              <option value="Open">{{ i18n.t('crm.stageOpen') }}</option>
              <option value="Won">{{ i18n.t('crm.stageWon') }}</option>
              <option value="Lost">{{ i18n.t('crm.stageLost') }}</option>
            </select>
          </label>
          <label
            >{{ i18n.t('crm.customer') }}
            <select
              name="filterCustomer"
              [(ngModel)]="customerFilter"
              (ngModelChange)="applyFilters()"
            >
              <option value="">{{ i18n.t('common.select') }}</option>
              @for (c of customers(); track c.id) {
                <option [value]="c.id">{{ c.name }}</option>
              }
            </select>
          </label>
          <div>
            <button type="submit" class="secondary">{{ i18n.t('common.search') }}</button>
          </div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ i18n.t('crm.dealNumber') }}</th>
                <th>{{ i18n.t('crm.customer') }}</th>
                <th>{{ i18n.t('crm.owner') }}</th>
                <th>{{ i18n.t('crm.expectedAmount') }}</th>
                <th>{{ i18n.t('crm.stage') }}</th>
                <th>{{ i18n.t('crm.total') }}</th>
                <th>{{ i18n.t('crm.updatedAt') }}</th>
                <th>{{ i18n.t('crm.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (d of deals(); track d.id) {
                <tr>
                  <td>{{ d.dealNumber }}</td>
                  <td>{{ d.customerName }}</td>
                  <td>
                    {{ d.ownerName }}
                    @if (d.ownerIsActive === false) {
                      <span class="status-badge status-suspended">{{
                        i18n.t('crm.inactive')
                      }}</span>
                    }
                  </td>
                  <td>{{ formatLakh(d.expectedAmount) }}</td>
                  <td>
                    <span
                      class="status-badge"
                      [class.status-active]="d.stage === 'Open' || d.stage === 'Won'"
                      [class.status-suspended]="d.stage === 'Lost'"
                      >{{ d.stage }}</span
                    >
                  </td>
                  <td>
                    {{
                      d.wonQuotationTotalAmount != null
                        ? formatLakh(d.wonQuotationTotalAmount)
                        : '-'
                    }}
                  </td>
                  <td>{{ formatDate(d.updatedAtUtc) }}</td>
                  <td class="actions">
                    <a [routerLink]="['/crm/deals', d.id]"
                      ><button type="button" class="secondary">{{ i18n.t('crm.open') }}</button></a
                    >
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8" class="muted">{{ i18n.t('crm.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pager
          [page]="page()"
          [pageSize]="pageSize()"
          [totalCount]="totalCount()"
          (pageChange)="changePage($event)"
        />
      </section>
    </div>
  `,
})
export class CrmDealsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly deals = signal<any[]>([]);
  readonly customers = signal<any[]>([]);
  readonly salespeople = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(50);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly showNew = signal(false);
  search = '';
  stage = '';
  customerFilter = '';
  customerId = '';
  ownerSalespersonId = '';
  expectedAmount: number | null = null;
  title = '';
  expectedCloseDate = '';
  notes = '';

  ngOnInit(): void {
    void this.init();
  }

  async init(): Promise<void> {
    try {
      const [customers, salespeople] = await Promise.all([
        firstValueFrom(this.crm.getCustomers()),
        firstValueFrom(this.crm.getSalespeople()),
      ]);
      this.customers.set(Array.isArray(customers) ? customers : []);
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
    } catch {
      /* filters tolerate unavailable reference lists */
    }
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(
        this.crm.getDeals({
          page: this.page(),
          pageSize: this.pageSize(),
          stage: this.stage || undefined,
          customerId: this.customerFilter || undefined,
          search: this.search || undefined,
        }),
      );
      this.deals.set(Array.isArray(result) ? result : (result?.items ?? []));
      this.totalCount.set(Array.isArray(result) ? result.length : Number(result?.totalCount ?? 0));
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  applyFilters(): void {
    this.page.set(1);
    void this.load();
  }
  changePage(p: number): void {
    this.page.set(p);
    void this.load();
  }
  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }
  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  async createDeal(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.crm.postDeal({
          customerId: this.customerId,
          ownerSalespersonId: this.ownerSalespersonId || undefined,
          expectedAmount: this.expectedAmount,
          title: this.title || undefined,
          expectedCloseDate: this.expectedCloseDate || undefined,
          notes: this.notes || undefined,
        }),
      );
      this.message.set(this.i18n.t('crm.dealCreated'));
      this.showNew.set(false);
      this.expectedAmount = null;
      this.title = '';
      this.notes = '';
      this.expectedCloseDate = '';
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }
}
