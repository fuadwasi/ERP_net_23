import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import {
  errorMessage,
  formatDhaka,
  formatLakh,
  initials,
  LOST_REASON_KEYS,
  statusKey,
  statusTone,
} from './crm-format';

@Component({
  selector: 'app-crm-deal-detail',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/deals">{{ i18n.t('crm.deals') }}</a>
            <span aria-hidden="true">/</span>
            <span>{{ deal()?.dealNumber || i18n.t('crm.dealOverview') }}</span>
          </nav>
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.dealOverview') }}</span
          >
          <h1>
            {{ deal()?.title || i18n.t('crm.dealOverview') }}
            @if (deal()) {
              <span class="muted"> · {{ deal().dealNumber }}</span>
            }
          </h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.dealOverviewSubtitle') }}</p>
          @if (deal()) {
            <div class="crm-pill-line" style="margin-top: 0.55rem">
              <span class="crm-badge crm-badge-{{ badgeTone(deal().stage) }}">
                {{ statusLabel(deal().stage) }}
              </span>
              <span class="crm-badge crm-badge-neutral">
                {{ i18n.t('crm.customer') }}: {{ deal().customerName }}
              </span>
              @if (deal().ownerIsActive === false) {
                <span class="crm-badge crm-badge-danger">{{ i18n.t('crm.inactive') }}</span>
              }
            </div>
          }
        </div>
        <div class="crm-hero-actions">
          <a class="crm-link-button" routerLink="/crm/deals">{{ i18n.t('crm.backToDeals') }}</a>
          <a class="crm-link-button" [routerLink]="['/crm/deals', dealId, 'audit']">
            {{ i18n.t('crm.viewAudit') }}
          </a>
          <button type="button" class="secondary" (click)="reload()">
            {{ i18n.t('common.refresh') }}
          </button>
          @if (deal()?.stage === 'Open') {
            <button type="button" (click)="createQuotation()">
              {{ i18n.t('crm.createQuotation') }}
            </button>
          }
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

      @if (deal()) {
        <section class="crm-metric-grid" aria-label="Deal summary">
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.expectedAmount') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">৳</span>
            </div>
            <div class="crm-metric-value">{{ formatLakh(deal().expectedAmount) }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.commercialDetails') }}</p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.wonValue') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">W</span>
            </div>
            <div class="crm-metric-value">
              {{ formatLakh(deal().wonQuotationTotalAmount) }}
            </div>
            <p class="crm-metric-hint">
              {{ i18n.t('crm.variance') }}: {{ formatLakh(deal().variance) }}
            </p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.customer') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">C</span>
            </div>
            <div class="crm-metric-value" style="font-size: 1.05rem">{{ deal().customerName }}</div>
            <p class="crm-metric-hint">{{ i18n.t('crm.customerList') }}</p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.owner') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">S</span>
            </div>
            <div class="crm-metric-value" style="font-size: 1.05rem">{{ deal().ownerName }}</div>
            <p class="crm-metric-hint">
              @if (deal().ownerIsActive === false) {
                {{ i18n.t('crm.ownerInactive') }}
              } @else {
                {{ i18n.t('crm.updatedAt') }}: {{ formatDate(deal().updatedAtUtc) }}
              }
            </p>
          </article>
        </section>
      }

      <section class="crm-grid-2">
        <div class="crm-card crm-table-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.quotationVersions') }}</h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.quotationVersionsSubtitle') }}</p>
            </div>
            @if (deal()?.stage === 'Open') {
              <button type="button" class="secondary" (click)="createQuotation()">
                {{ i18n.t('crm.createQuotation') }}
              </button>
            }
          </div>
          @if (versions().length) {
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ i18n.t('crm.version') }}</th>
                    <th>{{ i18n.t('crm.status') }}</th>
                    <th>{{ i18n.t('crm.approvalStatus') }}</th>
                    <th>{{ i18n.t('crm.total') }}</th>
                    <th>{{ i18n.t('crm.sentAt') }}</th>
                    <th>{{ i18n.t('crm.validUntil') }}</th>
                    <th>{{ i18n.t('crm.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (v of versions(); track v.id) {
                    <tr>
                      <td class="crm-amount">
                        {{ i18n.t('crm.versionShort') }}{{ v.versionNumber }}
                      </td>
                      <td>
                        <span class="crm-badge crm-badge-{{ badgeTone(v.status) }}">
                          {{ statusLabel(v.status) }}
                        </span>
                      </td>
                      <td>
                        <span class="crm-badge crm-badge-{{ badgeTone(v.approvalStatus) }}">
                          {{ statusLabel(v.approvalStatus) }}
                        </span>
                        @if (v.lastApprovalInvalidated) {
                          <span class="muted"> ({{ i18n.t('crm.invalidated') }})</span>
                        }
                      </td>
                      <td class="crm-amount">{{ formatLakh(v.totalAmount) }}</td>
                      <td>{{ formatDate(v.sentAtUtc) }}</td>
                      <td>{{ formatDate(v.validUntilUtc) }}</td>
                      <td>
                        <div class="crm-table-actions">
                          <a class="crm-link-button" [routerLink]="versionRoute(v.id)">
                            {{ i18n.t('crm.openWorkspace') }}
                          </a>
                          @if (v.status === 'Draft' && deal()?.stage === 'Open') {
                            <button type="button" class="secondary" (click)="createVersion(v.id)">
                              {{ i18n.t('crm.createVersion') }}
                            </button>
                          }
                        </div>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          } @else if (!loading()) {
            <div class="crm-empty">
              <span class="crm-empty-icon" aria-hidden="true">◎</span>
              <p class="crm-empty-title">{{ i18n.t('crm.noQuotations') }}</p>
              <p class="crm-empty-hint">{{ i18n.t('crm.noQuotationsHint') }}</p>
              @if (deal()?.stage === 'Open') {
                <button type="button" (click)="createQuotation()">
                  {{ i18n.t('crm.createFirstQuotation') }}
                </button>
              }
            </div>
          }
        </div>

        <div class="crm-side-stack">
          @if (deal()) {
            <section class="crm-card">
              <div class="crm-card-head">
                <div>
                  <h2 class="crm-card-title">{{ i18n.t('crm.dealActions') }}</h2>
                  <p class="crm-card-subtitle">{{ i18n.t('crm.dealActionsHint') }}</p>
                </div>
              </div>
              @if (deal().stage === 'Open') {
                <div class="crm-action-block">
                  <h3>{{ i18n.t('crm.markLost') }}</h3>
                  <p>{{ i18n.t('crm.markLostHint') }}</p>
                  <div class="crm-action-form">
                    <label
                      >{{ i18n.t('crm.reason') }}
                      <select name="lostReasonCode" [(ngModel)]="lostReasonCode">
                        @for (option of lostReasonOptions; track option.value) {
                          <option [value]="option.value">{{ i18n.t(option.key) }}</option>
                        }
                      </select>
                    </label>
                    <label
                      >{{ i18n.t('crm.reasonText') }}
                      <input
                        name="lostReasonText"
                        [(ngModel)]="lostReasonText"
                        [attr.placeholder]="i18n.t('crm.reasonText')"
                    /></label>
                    <button type="button" class="danger" (click)="markLost()">
                      {{ i18n.t('crm.markLost') }}
                    </button>
                  </div>
                </div>
                <div class="crm-action-block">
                  <h3>{{ i18n.t('crm.reassign') }}</h3>
                  <p>{{ i18n.t('crm.reassignHint') }}</p>
                  <div class="crm-action-form">
                    <label
                      >{{ i18n.t('crm.newOwner') }}
                      <select name="reassignOwner" [(ngModel)]="reassignOwnerId">
                        <option value="">{{ i18n.t('crm.selectOwner') }}</option>
                        @for (s of salespeople(); track s.id) {
                          <option [value]="s.id">{{ s.displayName }}</option>
                        }
                      </select>
                    </label>
                    <label
                      >{{ i18n.t('crm.reason') }}
                      <input name="reassignReason" [(ngModel)]="reassignReason" />
                    </label>
                    <button type="button" class="secondary" (click)="reassign()">
                      {{ i18n.t('crm.reassign') }}
                    </button>
                  </div>
                </div>
              } @else {
                <div class="crm-info-box">
                  <strong>{{ i18n.t('crm.dealFinalizedHint') }}</strong>
                  @if (deal().stage === 'Won') {
                    {{ i18n.t('crm.dealWonSummary') }} · {{ i18n.t('crm.wonQuotation') }}:
                    {{ formatLakh(deal().wonQuotationTotalAmount) }}
                  }
                  @if (deal().stage === 'Lost') {
                    {{ i18n.t('crm.dealLostSummary') }} · {{ i18n.t('crm.lostReason') }}:
                    {{ lostReasonLabel(deal().lostReasonCode) }}
                    {{ deal().lostReasonText || '' }}
                  }
                </div>
              }
            </section>

            <section class="crm-card">
              <div class="crm-card-head">
                <h2 class="crm-card-title">{{ i18n.t('crm.dealSummary') }}</h2>
              </div>
              <div class="crm-stack">
                <div class="crm-entity">
                  <span class="crm-avatar" aria-hidden="true">{{
                    initials(deal().customerName)
                  }}</span>
                  <div class="crm-entity-text">
                    <span class="crm-entity-name">{{ deal().customerName }}</span>
                    <span class="crm-entity-sub">{{ i18n.t('crm.customer') }}</span>
                  </div>
                </div>
                <div class="crm-entity">
                  <span class="crm-avatar" aria-hidden="true">{{
                    initials(deal().ownerName)
                  }}</span>
                  <div class="crm-entity-text">
                    <span class="crm-entity-name">{{ deal().ownerName }}</span>
                    <span class="crm-entity-sub">{{ i18n.t('crm.owner') }}</span>
                  </div>
                </div>
                @if (deal().expectedCloseDate) {
                  <div>
                    <span class="crm-metric-label">{{ i18n.t('crm.expectedClose') }}</span>
                    <p class="crm-metric-hint">{{ formatDate(deal().expectedCloseDate) }}</p>
                  </div>
                }
                @if (deal().notes) {
                  <div class="crm-info-box">
                    <strong>{{ i18n.t('crm.notesLabel') }}</strong>
                    {{ deal().notes }}
                  </div>
                }
              </div>
            </section>
          }
        </div>
      </section>
    </div>
  `,
})
export class CrmDealDetailComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly deal = signal<any>(null);
  readonly versions = signal<any[]>([]);
  readonly salespeople = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  dealId = '';
  lostReasonCode = 'PriceTooHigh';
  lostReasonText = '';
  reassignOwnerId = '';
  reassignReason = '';
  readonly lostReasonOptions = Object.keys(LOST_REASON_KEYS).map((value) => ({
    value,
    key: LOST_REASON_KEYS[value],
  }));

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      this.dealId = params.get('id') ?? '';
      void this.reload();
    });
  }

  async reload(): Promise<void> {
    if (!this.dealId) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const [deal, versions, salespeople] = await Promise.all([
        firstValueFrom(this.crm.getDeal(this.dealId)),
        firstValueFrom(this.crm.getDealQuotations(this.dealId)),
        firstValueFrom(this.crm.getSalespeople()).catch(() => []),
      ]);
      this.deal.set(deal);
      this.versions.set(Array.isArray(versions) ? versions : []);
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  formatLakh(value: any): string {
    return formatLakh(value, this.i18n.locale());
  }

  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  initials(value: any): string {
    return initials(value);
  }

  statusLabel(value: any): string {
    const key = statusKey(value);
    return key ? this.i18n.t(key) : String(value ?? '');
  }

  badgeTone(value: any): string {
    return statusTone(value);
  }

  lostReasonLabel(code: any): string {
    const key = LOST_REASON_KEYS[String(code ?? '')];
    return key ? this.i18n.t(key) : String(code ?? '-');
  }

  versionRoute(id: string): any[] {
    return ['/crm/deals', this.dealId, 'quotations', id];
  }

  private async run(action: () => Promise<any>): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(this.i18n.t('crm.success'));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async createQuotation(): Promise<void> {
    await this.run(async () => {
      const created = await firstValueFrom(this.crm.createQuotation(this.dealId));
      await this.reload();
      if (created?.id) {
        await this.router.navigate(this.versionRoute(created.id));
      }
    });
  }

  async createVersion(id: string): Promise<void> {
    await this.run(async () => {
      const created = await firstValueFrom(this.crm.createVersion(id));
      await this.reload();
      if (created?.id) {
        await this.router.navigate(this.versionRoute(created.id));
      }
    });
  }

  async markLost(): Promise<void> {
    await this.run(async () => {
      this.deal.set(
        await firstValueFrom(
          this.crm.markDealLost(this.dealId, {
            reasonCode: this.lostReasonCode,
            reasonText: this.lostReasonText || undefined,
          }),
        ),
      );
      await this.reload();
    });
  }

  async reassign(): Promise<void> {
    await this.run(async () => {
      this.deal.set(
        await firstValueFrom(
          this.crm.reassignDeal(this.dealId, {
            ownerSalespersonId: this.reassignOwnerId,
            reason: this.reassignReason,
          }),
        ),
      );
      await this.reload();
    });
  }
}
