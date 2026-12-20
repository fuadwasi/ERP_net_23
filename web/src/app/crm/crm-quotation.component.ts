import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import {
  ACCEPTANCE_CHANNELS,
  ACCEPTANCE_CHANNEL_KEYS,
  errorMessage,
  formatDhaka,
  formatLakh,
  statusKey,
  statusTone,
} from './crm-format';

@Component({
  selector: 'app-crm-quotation',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/deals">{{ i18n.t('crm.deals') }}</a>
            <span aria-hidden="true">/</span>
            <a [routerLink]="['/crm/deals', dealId]">{{ deal()?.dealNumber || dealId }}</a>
            <span aria-hidden="true">/</span>
            <span> {{ i18n.t('crm.versionShort') }}{{ quotation()?.versionNumber || '-' }} </span>
          </nav>
          <span class="crm-eyebrow">
            {{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.quotationWorkspace') }}
          </span>
          @if (quotation()) {
            <h1>
              {{ i18n.t('crm.title') }} {{ i18n.t('crm.version') }}
              {{ quotation().versionNumber }}
            </h1>
            <p class="crm-hero-subtitle">{{ i18n.t('crm.quotationWorkspaceSubtitle') }}</p>
            <div class="crm-pill-line" style="margin-top: 0.55rem">
              <span class="crm-badge crm-badge-{{ badgeTone(quotation().status) }}">
                {{ statusLabel(quotation().status) }}
              </span>
              <span class="crm-badge crm-badge-{{ badgeTone(quotation().approvalStatus) }}">
                {{ i18n.t('crm.approvalStatus') }}: {{ statusLabel(quotation().approvalStatus) }}
              </span>
              @if (quotation().lastApprovalInvalidated) {
                <span class="crm-badge crm-badge-danger">{{ i18n.t('crm.invalidated') }}</span>
              }
              <span class="crm-badge crm-badge-neutral">
                {{ deal()?.customerName || quotation().customerName || '-' }}
              </span>
            </div>
          } @else {
            <h1>{{ i18n.t('crm.quotationWorkspace') }}</h1>
            <p class="crm-hero-subtitle">{{ i18n.t('crm.quotationWorkspaceSubtitle') }}</p>
          }
        </div>
        <div class="crm-hero-actions">
          <a class="crm-link-button" [routerLink]="['/crm/deals', dealId]">
            {{ i18n.t('crm.backToDeal') }}
          </a>
          <a
            class="crm-link-button"
            [routerLink]="['/crm/deals', dealId, 'quotations', quotationId, 'audit']"
          >
            {{ i18n.t('crm.viewAudit') }}
          </a>
          <button type="button" class="secondary" (click)="reload()">
            {{ i18n.t('common.refresh') }}
          </button>
          @if (quotation()) {
            <button type="button" class="secondary" (click)="downloadPdf()">
              {{ i18n.t('crm.downloadPdf') }}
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

      @if (quotation()) {
        <section class="crm-metric-grid" aria-label="Quotation summary">
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.total') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">৳</span>
            </div>
            <div class="crm-metric-value">{{ formatLakh(quotation().totalAmount) }}</div>
            <p class="crm-metric-hint">{{ quotation().currency }}</p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.status') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">S</span>
            </div>
            <div class="crm-metric-value" style="font-size: 1.08rem">
              {{ statusLabel(quotation().status) }}
            </div>
            <p class="crm-metric-hint">{{ i18n.t('crm.quotationStatus') }}</p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.approvalStatus') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">A</span>
            </div>
            <div class="crm-metric-value" style="font-size: 1.08rem">
              {{ statusLabel(quotation().approvalStatus) }}
            </div>
            <p class="crm-metric-hint">{{ i18n.t('crm.workflow') }}</p>
          </article>
          <article class="crm-metric">
            <div class="crm-metric-top">
              <span class="crm-metric-label">{{ i18n.t('crm.validUntil') }}</span>
              <span class="crm-metric-icon" aria-hidden="true">V</span>
            </div>
            <div class="crm-metric-value" style="font-size: 1.02rem">
              {{ formatDate(quotation().validUntilUtc) }}
            </div>
            <p class="crm-metric-hint">{{ i18n.t('crm.expectedClose') }}</p>
          </article>
        </section>

        @if (quotation().warnings?.length) {
          <section class="crm-card">
            <div class="crm-warning-box">
              @for (w of quotation().warnings; track w) {
                <div role="alert">{{ w }}</div>
              }
            </div>
          </section>
        }

        <section class="crm-grid-2">
          <div class="crm-stack">
            <section class="crm-card crm-table-card">
              <div class="crm-card-head">
                <div>
                  <h2 class="crm-card-title">{{ i18n.t('crm.lineItems') }}</h2>
                  <p class="crm-card-subtitle">{{ i18n.t('crm.lineItemsSubtitle') }}</p>
                </div>
                <span class="crm-badge crm-badge-neutral">
                  {{ (quotation().lines || []).length }} {{ i18n.t('crm.lines') }}
                </span>
              </div>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{{ i18n.t('crm.product') }}</th>
                      <th>{{ i18n.t('crm.quantity') }}</th>
                      <th>{{ i18n.t('crm.unitPrice') }}</th>
                      <th>{{ i18n.t('crm.lineTotal') }}</th>
                      <th>{{ i18n.t('crm.actions') }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of quotation().lines || []; track l.id) {
                      <tr>
                        <td>
                          <div class="crm-entity">
                            <span class="crm-avatar" aria-hidden="true">{{
                              l.productCodeSnapshot?.slice(0, 2)
                            }}</span>
                            <div class="crm-entity-text">
                              <span class="crm-entity-name">{{ l.productNameSnapshot }}</span>
                              <span class="crm-entity-sub">
                                {{ l.productCodeSnapshot }} · {{ i18n.t('crm.versionShort')
                                }}{{ l.priceListVersion }}
                              </span>
                            </div>
                          </div>
                        </td>
                        <td>
                          @if (quotation().status === 'Draft') {
                            <div class="crm-table-actions">
                              <input
                                type="number"
                                min="1"
                                step="1"
                                style="width: 5.2rem"
                                [name]="'lineQty-' + l.id"
                                [ngModel]="lineQuantities[l.id] ?? l.quantity"
                                (ngModelChange)="lineQuantities[l.id] = $event"
                                [attr.aria-label]="i18n.t('crm.quantity')"
                              />
                              <button
                                type="button"
                                class="secondary"
                                (click)="updateLine(l.id, lineQuantities[l.id] ?? l.quantity)"
                              >
                                {{ i18n.t('common.save') }}
                              </button>
                            </div>
                          } @else {
                            {{ l.quantity }}
                          }
                        </td>
                        <td class="crm-amount">{{ formatLakh(l.unitPriceSnapshot) }}</td>
                        <td class="crm-amount">{{ formatLakh(l.lineTotal) }}</td>
                        <td>
                          @if (quotation().status === 'Draft') {
                            <button type="button" class="danger" (click)="removeLine(l.id)">
                              {{ i18n.t('crm.remove') }}
                            </button>
                          } @else {
                            <span class="muted">-</span>
                          }
                        </td>
                      </tr>
                    } @empty {
                      <tr>
                        <td colspan="5">
                          <div class="crm-empty">
                            <span class="crm-empty-icon" aria-hidden="true">◎</span>
                            <p class="crm-empty-title">{{ i18n.t('crm.noData') }}</p>
                            <p class="crm-empty-hint">{{ i18n.t('crm.addLineHint') }}</p>
                          </div>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </section>

            @if (quotation().status === 'Draft') {
              <section class="crm-card">
                <div class="crm-card-head">
                  <div>
                    <h2 class="crm-card-title">{{ i18n.t('crm.addProductLine') }}</h2>
                    <p class="crm-card-subtitle">{{ i18n.t('crm.addLineHint') }}</p>
                  </div>
                </div>
                <div class="form-grid">
                  <label
                    >{{ i18n.t('crm.product') }}
                    <select name="productId" [(ngModel)]="productId">
                      <option value="">{{ i18n.t('common.select') }}</option>
                      @for (p of products(); track p.id) {
                        <option [value]="p.id">{{ p.code }} — {{ p.name }}</option>
                      }
                    </select>
                  </label>
                  <label
                    >{{ i18n.t('crm.quantity') }}
                    <input name="quantity" type="number" min="1" step="1" [(ngModel)]="quantity" />
                  </label>
                  <div class="crm-toolbar-actions">
                    <button type="button" class="secondary" (click)="addLine()">
                      {{ i18n.t('crm.addLine') }}
                    </button>
                  </div>
                </div>
              </section>

              <section class="crm-card">
                <div class="crm-card-head">
                  <div>
                    <h2 class="crm-card-title">{{ i18n.t('crm.priceRefresh') }}</h2>
                    <p class="crm-card-subtitle">{{ i18n.t('crm.priceRefreshSubtitle') }}</p>
                  </div>
                </div>
                <div class="crm-toolbar-actions">
                  <button type="button" class="secondary" (click)="refreshPrices(false)">
                    {{ i18n.t('crm.refreshPreview') }}
                  </button>
                  <button type="button" class="secondary" (click)="refreshPrices(true)">
                    {{ i18n.t('crm.refreshApply') }}
                  </button>
                </div>
                @if (preview(); as p) {
                  <div class="crm-preview-box">
                    <h3>
                      {{ i18n.t('crm.previewTitle') }}: {{ formatLakh(p.totalBefore) }} →
                      {{ formatLakh(p.totalAfter) }}
                    </h3>
                    @if (p.differences?.length) {
                      <div class="table-wrap">
                        <table>
                          <thead>
                            <tr>
                              <th>{{ i18n.t('crm.product') }}</th>
                              <th>{{ i18n.t('crm.oldPrice') }}</th>
                              <th>{{ i18n.t('crm.newPrice') }}</th>
                              <th>{{ i18n.t('crm.oldTotal') }}</th>
                              <th>{{ i18n.t('crm.newTotal') }}</th>
                            </tr>
                          </thead>
                          <tbody>
                            @for (d of p.differences; track d.lineId) {
                              <tr>
                                <td>{{ d.productName }}</td>
                                <td class="crm-amount">{{ formatLakh(d.oldUnitPrice) }}</td>
                                <td class="crm-amount">{{ formatLakh(d.newUnitPrice) }}</td>
                                <td class="crm-amount">{{ formatLakh(d.oldLineTotal) }}</td>
                                <td class="crm-amount">{{ formatLakh(d.newLineTotal) }}</td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    } @else {
                      <p class="muted">{{ i18n.t('crm.noPreviewDifferences') }}</p>
                    }
                  </div>
                }
              </section>
            }
          </div>

          <aside class="crm-card">
            <div class="crm-card-head">
              <div>
                <h2 class="crm-card-title">{{ i18n.t('crm.workflow') }}</h2>
                <p class="crm-card-subtitle">{{ i18n.t('crm.workflowSubtitle') }}</p>
              </div>
            </div>

            @if (quotation().status === 'Draft') {
              <div class="crm-action-block">
                <h3>{{ i18n.t('crm.approvalActions') }}</h3>
                @if (quotation().approvalStatus === 'Pending') {
                  <p>{{ i18n.t('crm.pendingApprovalHint') }}</p>
                  <div class="crm-action-form">
                    <label
                      >{{ i18n.t('crm.comment') }}
                      <input
                        name="approvalComment"
                        [(ngModel)]="approvalComment"
                        [attr.placeholder]="i18n.t('crm.decisionNoteHint')"
                    /></label>
                    <div class="crm-toolbar-actions">
                      <button type="button" (click)="approve()">{{ i18n.t('crm.approve') }}</button>
                      <button type="button" class="danger" (click)="rejectApproval()">
                        {{ i18n.t('crm.rejectApproval') }}
                      </button>
                    </div>
                  </div>
                } @else {
                  <p>{{ i18n.t('crm.draftHint') }}</p>
                  <div class="crm-action-form">
                    <label
                      >{{ i18n.t('crm.comment') }}
                      <input
                        name="approvalComment"
                        [(ngModel)]="approvalComment"
                        [attr.placeholder]="i18n.t('crm.decisionNoteHint')"
                    /></label>
                    <button type="button" (click)="submitApproval()">
                      {{ i18n.t('crm.submitApproval') }}
                    </button>
                  </div>
                }
              </div>
              <div class="crm-action-block">
                <h3>{{ i18n.t('crm.sendActions') }}</h3>
                <p>{{ i18n.t('crm.draftHint') }}</p>
                <div class="crm-toolbar-actions">
                  <button type="button" (click)="send()">{{ i18n.t('crm.send') }}</button>
                  <button type="button" class="danger" (click)="discard()">
                    {{ i18n.t('crm.discard') }}
                  </button>
                </div>
              </div>
            } @else if (quotation().status === 'Sent') {
              <div class="crm-action-block">
                <h3>{{ i18n.t('crm.acceptanceActions') }}</h3>
                <p>{{ i18n.t('crm.sentHint') }}</p>
                <div class="crm-action-form">
                  <label
                    >{{ i18n.t('crm.evidenceType') }}
                    <select name="evidenceType" [(ngModel)]="evidenceType">
                      @for (channel of channels; track channel) {
                        <option [value]="channel">{{ channelLabel(channel) }}</option>
                      }
                    </select>
                  </label>
                  <label
                    >{{ i18n.t('crm.evidenceReference') }}
                    <input
                      name="evidenceReference"
                      [(ngModel)]="evidenceReference"
                      [attr.placeholder]="i18n.t('crm.evidencePlaceholder')"
                  /></label>
                  <label
                    >{{ i18n.t('crm.channel') }}
                    <select name="channel" [(ngModel)]="channel">
                      @for (item of channels; track item) {
                        <option [value]="item">{{ channelLabel(item) }}</option>
                      }
                    </select>
                  </label>
                  <label
                    >{{ i18n.t('crm.withdrawalReason') }}
                    <input
                      name="note"
                      [(ngModel)]="note"
                      [attr.placeholder]="i18n.t('crm.withdrawalReason')"
                  /></label>
                </div>
              </div>
              <div class="crm-action-block">
                <h3>{{ i18n.t('crm.acceptanceEvidence') }}</h3>
                <p>{{ i18n.t('crm.acceptanceHint') }}</p>
                <div class="crm-toolbar-actions">
                  <button type="button" (click)="accept()">{{ i18n.t('crm.accept') }}</button>
                  <button type="button" class="secondary" (click)="reject()">
                    {{ i18n.t('crm.rejectQuotation') }}
                  </button>
                  <button type="button" class="danger" (click)="withdraw()">
                    {{ i18n.t('crm.withdraw') }}
                  </button>
                </div>
              </div>
            } @else {
              <div class="crm-info-box">
                <strong>{{ i18n.t('crm.status') }}: {{ statusLabel(quotation().status) }}</strong>
                {{ i18n.t('crm.quotationWorkspaceSubtitle') }}
              </div>
            }
          </aside>
        </section>
      }
    </div>
  `,
})
export class CrmQuotationComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly route = inject(ActivatedRoute);
  readonly deal = signal<any>(null);
  readonly quotation = signal<any>(null);
  readonly products = signal<any[]>([]);
  readonly preview = signal<any>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  dealId = '';
  quotationId = '';
  lineQuantities: Record<string, number> = {};
  productId = '';
  quantity: number | null = 1;
  approvalComment = '';
  evidenceType = 'SignedCopy';
  evidenceReference = '';
  channel = 'SignedCopy';
  note = '';
  readonly channels = ACCEPTANCE_CHANNELS;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      this.dealId = params.get('id') ?? '';
      this.quotationId = params.get('quotationId') ?? '';
      void this.reload();
    });
  }

  async reload(): Promise<void> {
    if (!this.dealId || !this.quotationId) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const [deal, quotation, products] = await Promise.all([
        firstValueFrom(this.crm.getDeal(this.dealId)).catch(() => null),
        firstValueFrom(this.crm.getQuotation(this.quotationId)),
        firstValueFrom(this.crm.getProducts()).catch(() => []),
      ]);
      if (deal) this.deal.set(deal);
      this.quotation.set(quotation);
      this.products.set(Array.isArray(products) ? products : []);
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

  statusLabel(value: any): string {
    const key = statusKey(value);
    return key ? this.i18n.t(key) : String(value ?? '');
  }

  badgeTone(value: any): string {
    return statusTone(value);
  }

  channelLabel(value: string): string {
    const key = ACCEPTANCE_CHANNEL_KEYS[value];
    return key ? this.i18n.t(key) : value;
  }

  private key(): string {
    return (globalThis.crypto as any)?.randomUUID?.() ?? String(Date.now()) + Math.random();
  }

  private async run(action: () => Promise<any>, successKey = 'crm.success'): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(this.i18n.t(successKey));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async addLine(): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(
          this.crm.addLine(id, { productId: this.productId, quantity: this.quantity }),
        ),
      );
    });
  }

  async removeLine(lineId: string): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.deleteLine(id, lineId)));
    });
  }

  async updateLine(lineId: string, quantity: number): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.updateLine(id, lineId, { quantity })));
    });
  }

  async refreshPrices(apply: boolean): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      const result = await firstValueFrom(this.crm.refreshPrices(id, apply));
      if (apply) {
        this.preview.set(null);
        if (result?.quotation) this.quotation.set(result.quotation);
      } else {
        this.preview.set({
          totalBefore: result?.totalBefore ?? 0,
          totalAfter: result?.totalAfter ?? 0,
          differences: result?.differences ?? [],
        });
      }
    });
  }

  async submitApproval(): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(this.crm.submitApproval(id, this.approvalComment || undefined)),
      );
    });
  }

  async approve(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(
          this.crm.approve(
            q.id,
            { comment: this.approvalComment, expectedContentHash: q.contentHash },
            this.key(),
          ),
        ),
      );
    });
  }

  async rejectApproval(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(this.crm.rejectApproval(q.id, { comment: this.approvalComment })),
      );
    });
  }

  async send(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.send(q.id, this.key())));
    });
  }

  async accept(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(
          this.crm.accept(
            q.id,
            {
              evidenceType: this.evidenceType,
              evidenceReference: this.evidenceReference,
              channel: this.channel,
            },
            this.key(),
          ),
        ),
      );
      await this.reload();
    });
  }

  async reject(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.reject(q.id, { note: this.note })));
    });
  }

  async withdraw(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.withdraw(q.id, { reason: this.note })));
    });
  }

  async discard(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.discard(q.id)));
    });
  }

  async downloadPdf(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    this.error.set('');
    try {
      const blob = await firstValueFrom(this.crm.getQuotationPdf(q.id));
      if (typeof URL !== 'undefined' && typeof URL.createObjectURL === 'function') {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `quotation-${q.versionNumber}.pdf`;
        anchor.click();
        URL.revokeObjectURL(url);
      }
    } catch (e) {
      this.error.set(errorMessage(e) || this.i18n.t('crm.pdfError'));
    }
  }
}
