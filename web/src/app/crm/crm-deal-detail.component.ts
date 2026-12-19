import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-deal-detail',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>
          {{ i18n.t('crm.dealDetail') }}
          @if (deal()) {
            — {{ deal().dealNumber }}
          }
        </h1>
        <button type="button" class="secondary" (click)="reload()">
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

      @if (deal()) {
        <section class="card">
          <h2>{{ deal().title || deal().dealNumber }}</h2>
          <p>{{ i18n.t('crm.customer') }}: {{ deal().customerName }}</p>
          <p>
            {{ i18n.t('crm.owner') }}: {{ deal().ownerName }}
            @if (deal().ownerIsActive === false) {
              <span class="status-badge status-suspended">{{ i18n.t('crm.inactive') }}</span>
            }
          </p>
          <p>{{ i18n.t('crm.expectedAmount') }}: {{ formatLakh(deal().expectedAmount) }}</p>
          <p>
            {{ i18n.t('crm.stage') }}: <span class="status-badge">{{ deal().stage }}</span>
          </p>
          @if (deal().stage === 'Won') {
            <p>
              {{ i18n.t('crm.wonValue') }}: {{ formatLakh(deal().wonQuotationTotalAmount) }} ({{
                i18n.t('crm.variance')
              }}: {{ formatLakh(deal().variance) }})
            </p>
          }
          @if (deal().stage === 'Lost') {
            <p>
              {{ i18n.t('crm.reason') }}: {{ deal().lostReasonCode }}
              {{ deal().lostReasonText || '' }}
            </p>
          }
          @if (deal().stage === 'Open') {
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.reason') }}
                <select name="lostReasonCode" [(ngModel)]="lostReasonCode">
                  <option value="PriceTooHigh">PriceTooHigh</option>
                  <option value="CustomerChoseCompetitor">CustomerChoseCompetitor</option>
                  <option value="ProjectPostponed">ProjectPostponed</option>
                  <option value="NoResponse">NoResponse</option>
                  <option value="Other">Other</option>
                </select>
              </label>
              <label
                >{{ i18n.t('crm.reasonText')
                }}<input name="lostReasonText" [(ngModel)]="lostReasonText"
              /></label>
              <div>
                <button type="button" class="danger" (click)="markLost()">
                  {{ i18n.t('crm.markLost') }}
                </button>
              </div>
              <label
                >{{ i18n.t('crm.newOwner') }}
                <select name="reassignOwner" [(ngModel)]="reassignOwnerId">
                  <option value="">{{ i18n.t('common.select') }}</option>
                  @for (s of salespeople(); track s.id) {
                    <option [value]="s.id">{{ s.displayName }}</option>
                  }
                </select>
              </label>
              <label
                >{{ i18n.t('crm.reason')
                }}<input name="reassignReason" [(ngModel)]="reassignReason"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="reassign()">
                  {{ i18n.t('crm.reassign') }}
                </button>
              </div>
            </div>
          }
          <div class="actions">
            <button type="button" (click)="createQuotation()">
              {{ i18n.t('crm.createQuotation') }}
            </button>
            <button type="button" class="secondary" (click)="loadDealAudit()">
              {{ i18n.t('crm.audit') }}
            </button>
          </div>
        </section>

        <section class="card">
          <h2>{{ i18n.t('crm.dealQuotations') }}</h2>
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
                    <td>{{ v.versionNumber }}</td>
                    <td>
                      <span class="status-badge">{{ v.status }}</span>
                    </td>
                    <td>
                      {{ v.approvalStatus }}
                      @if (v.lastApprovalInvalidated) {
                        <span class="muted">({{ i18n.t('crm.invalidated') }})</span>
                      }
                    </td>
                    <td>{{ formatLakh(v.totalAmount) }}</td>
                    <td>{{ formatDate(v.sentAtUtc) }}</td>
                    <td>{{ formatDate(v.validUntilUtc) }}</td>
                    <td class="actions">
                      <button type="button" class="secondary" (click)="selectQuotation(v.id)">
                        {{ i18n.t('crm.open') }}
                      </button>
                      @if (v.status === 'Draft') {
                        <button type="button" class="secondary" (click)="createVersion(v.id)">
                          {{ i18n.t('crm.createVersion') }}
                        </button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="muted">{{ i18n.t('crm.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }

      @if (quotation()) {
        <section class="card">
          <h2>
            {{ i18n.t('crm.title') }} {{ i18n.t('crm.version') }} {{ quotation().versionNumber }} —
            {{ quotation().status }}
          </h2>
          <p>
            {{ i18n.t('crm.approvalStatus') }}: {{ quotation().approvalStatus }}
            @if (quotation().lastApprovalInvalidated) {
              ({{ i18n.t('crm.invalidated') }})
            }
          </p>
          <p>
            {{ i18n.t('crm.total') }}: {{ formatLakh(quotation().totalAmount) }} —
            {{ i18n.t('crm.validUntil') }}: {{ formatDate(quotation().validUntilUtc) }}
          </p>
          @for (w of quotation().warnings || []; track w) {
            <p class="error" role="alert">{{ w }}</p>
          }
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
                      {{ l.productCodeSnapshot }} — {{ l.productNameSnapshot }} (v{{
                        l.priceListVersion
                      }})
                    </td>
                    <td>
                      @if (quotation().status === 'Draft') {
                        <input
                          type="number"
                          min="1"
                          step="1"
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
                      } @else {
                        {{ l.quantity }}
                      }
                    </td>
                    <td>{{ formatLakh(l.unitPriceSnapshot) }}</td>
                    <td>{{ formatLakh(l.lineTotal) }}</td>
                    <td class="actions">
                      @if (quotation().status === 'Draft') {
                        <button type="button" class="danger" (click)="removeLine(l.id)">
                          {{ i18n.t('crm.remove') }}
                        </button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">{{ i18n.t('crm.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          @if (quotation().status === 'Draft') {
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.product') }}
                <select name="productId" [(ngModel)]="productId">
                  <option value="">{{ i18n.t('common.select') }}</option>
                  @for (p of products(); track p.id) {
                    <option [value]="p.id">{{ p.name }}</option>
                  }
                </select>
              </label>
              <label
                >{{ i18n.t('crm.quantity')
                }}<input name="quantity" type="number" min="1" step="1" [(ngModel)]="quantity"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="addLine()">
                  {{ i18n.t('crm.addLine') }}
                </button>
              </div>
            </div>
            <div class="actions">
              <button type="button" class="secondary" (click)="refreshPrices(false)">
                {{ i18n.t('crm.refreshPreview') }}
              </button>
              <button type="button" class="secondary" (click)="refreshPrices(true)">
                {{ i18n.t('crm.refreshApply') }}
              </button>
              <button type="button" (click)="submitApproval()">
                {{ i18n.t('crm.submitApproval') }}
              </button>
              <button type="button" (click)="send()">{{ i18n.t('crm.send') }}</button>
              <button type="button" class="danger" (click)="discard()">
                {{ i18n.t('crm.discard') }}
              </button>
            </div>
            @if (preview(); as p) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>
                  {{ i18n.t('crm.refreshPreview') }}: {{ formatLakh(p.totalBefore) }} →
                  {{ formatLakh(p.totalAfter) }}
                </h3>
                <div class="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>{{ i18n.t('crm.product') }}</th>
                        <th>{{ i18n.t('crm.unitPrice') }}</th>
                        <th>{{ i18n.t('crm.total') }}</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (d of p.differences; track d.lineId) {
                        <tr>
                          <td>{{ d.productName }}</td>
                          <td>
                            {{ formatLakh(d.oldUnitPrice) }} → {{ formatLakh(d.newUnitPrice) }}
                          </td>
                          <td>
                            {{ formatLakh(d.oldLineTotal) }} → {{ formatLakh(d.newLineTotal) }}
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              </div>
            }
          }
          @if (quotation().status === 'Draft' && quotation().approvalStatus === 'Pending') {
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.comment')
                }}<input name="approvalComment" [(ngModel)]="approvalComment"
              /></label>
              <div class="actions">
                <button type="button" (click)="approve()">{{ i18n.t('crm.approve') }}</button>
                <button type="button" class="danger" (click)="rejectApproval()">
                  {{ i18n.t('crm.rejectApproval') }}
                </button>
              </div>
            </div>
          }
          @if (quotation().status === 'Sent') {
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.evidenceType')
                }}<input name="evidenceType" [(ngModel)]="evidenceType"
              /></label>
              <label
                >{{ i18n.t('crm.evidenceReference')
                }}<input name="evidenceReference" [(ngModel)]="evidenceReference"
              /></label>
              <label
                >{{ i18n.t('crm.channel') }}<input name="channel" [(ngModel)]="channel"
              /></label>
              <label>{{ i18n.t('crm.note') }}<input name="note" [(ngModel)]="note" /></label>
              <div class="actions">
                <button type="button" (click)="accept()">{{ i18n.t('crm.accept') }}</button>
                <button type="button" class="secondary" (click)="reject()">
                  {{ i18n.t('crm.rejectQuotation') }}
                </button>
                <button type="button" class="danger" (click)="withdraw()">
                  {{ i18n.t('crm.withdraw') }}
                </button>
              </div>
            </div>
          }
          <div class="actions">
            <button type="button" class="secondary" (click)="downloadPdf()">
              {{ i18n.t('crm.downloadPdf') }}
            </button>
            <button type="button" class="secondary" (click)="loadQuotationAudit()">
              {{ i18n.t('crm.audit') }}
            </button>
          </div>
        </section>
      }

      @if (audit().length) {
        <section class="card">
          <h2>{{ i18n.t('crm.audit') }}</h2>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ i18n.t('crm.action') }}</th>
                  <th>{{ i18n.t('crm.actor') }}</th>
                  <th>{{ i18n.t('crm.time') }}</th>
                  <th>{{ i18n.t('crm.description') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (a of audit(); track a.id) {
                  <tr>
                    <td>{{ a.action }}</td>
                    <td>{{ a.actorUserId || '-' }}</td>
                    <td>{{ formatDate(a.occurredAtUtc) }}</td>
                    <td>
                      <code>{{ a.detailsJson }}</code>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
    </div>
  `,
})
export class CrmDealDetailComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly route = inject(ActivatedRoute);
  readonly deal = signal<any>(null);
  readonly versions = signal<any[]>([]);
  readonly quotation = signal<any>(null);
  readonly products = signal<any[]>([]);
  readonly salespeople = signal<any[]>([]);
  readonly audit = signal<any[]>([]);
  readonly preview = signal<any>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  dealId = '';
  quotationId = '';
  lineQuantities: Record<string, number> = {};
  lostReasonCode = 'PriceTooHigh';
  lostReasonText = '';
  reassignOwnerId = '';
  reassignReason = '';
  productId = '';
  quantity: number | null = 1;
  approvalComment = '';
  evidenceType = 'SignedCopy';
  evidenceReference = '';
  channel = 'SignedCopy';
  note = '';

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      this.dealId = params.get('id') ?? '';
      this.quotationId = params.get('quotationId') ?? '';
      void this.reload();
    });
  }

  async reload(): Promise<void> {
    if (!this.dealId) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const [deal, versions, products, salespeople] = await Promise.all([
        firstValueFrom(this.crm.getDeal(this.dealId)),
        firstValueFrom(this.crm.getDealQuotations(this.dealId)),
        firstValueFrom(this.crm.getProducts()).catch(() => []),
        firstValueFrom(this.crm.getSalespeople()).catch(() => []),
      ]);
      this.deal.set(deal);
      this.versions.set(Array.isArray(versions) ? versions : []);
      this.products.set(Array.isArray(products) ? products : []);
      this.salespeople.set(Array.isArray(salespeople) ? salespeople : []);
      const wanted = this.quotationId || this.quotation()?.id;
      if (wanted && Array.isArray(versions) && versions.some((v) => v.id === wanted))
        await this.selectQuotation(wanted);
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
  private key(): string {
    return (globalThis.crypto as any)?.randomUUID?.() ?? String(Date.now()) + Math.random();
  }

  private async run(action: () => Promise<any>, successKey: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(this.i18n.t(successKey));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async createQuotation(): Promise<void> {
    await this.run(async () => {
      const created = await firstValueFrom(this.crm.createQuotation(this.dealId));
      await this.reload();
      if (created?.id) await this.selectQuotation(created.id);
    }, 'crm.success');
  }

  async selectQuotation(id: string): Promise<void> {
    this.error.set('');
    try {
      this.quotation.set(await firstValueFrom(this.crm.getQuotation(id)));
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async createVersion(id: string): Promise<void> {
    await this.run(async () => {
      const created = await firstValueFrom(this.crm.createVersion(id));
      await this.reload();
      await this.selectQuotation(created.id);
    }, 'crm.success');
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
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async removeLine(lineId: string): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.deleteLine(id, lineId)));
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async updateLine(lineId: string, quantity: number): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.updateLine(id, lineId, { quantity })));
      await this.reloadVersionsOnly();
    }, 'crm.success');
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
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async submitApproval(): Promise<void> {
    const id = this.quotation()?.id;
    if (!id) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(this.crm.submitApproval(id, this.approvalComment || undefined)),
      );
      await this.reloadVersionsOnly();
    }, 'crm.success');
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
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async rejectApproval(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(
        await firstValueFrom(this.crm.rejectApproval(q.id, { comment: this.approvalComment })),
      );
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async send(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.send(q.id, this.key())));
      await this.reloadVersionsOnly();
    }, 'crm.success');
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
    }, 'crm.success');
  }

  async reject(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.reject(q.id, { note: this.note })));
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async withdraw(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.withdraw(q.id, { reason: this.note })));
      await this.reloadVersionsOnly();
    }, 'crm.success');
  }

  async discard(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.quotation.set(await firstValueFrom(this.crm.discard(q.id)));
      await this.reloadVersionsOnly();
    }, 'crm.success');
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
    }, 'crm.success');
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
    }, 'crm.success');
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

  async loadDealAudit(): Promise<void> {
    await this.run(async () => {
      this.audit.set(await firstValueFrom(this.crm.getDealAudit(this.dealId)));
    }, 'crm.success');
  }

  async loadQuotationAudit(): Promise<void> {
    const q = this.quotation();
    if (!q) return;
    await this.run(async () => {
      this.audit.set(await firstValueFrom(this.crm.getQuotationAudit(q.id)));
    }, 'crm.success');
  }

  private async reloadVersionsOnly(): Promise<void> {
    try {
      const versions = await firstValueFrom(this.crm.getDealQuotations(this.dealId));
      this.versions.set(Array.isArray(versions) ? versions : []);
      const deal = await firstValueFrom(this.crm.getDeal(this.dealId));
      this.deal.set(deal);
    } catch {
      /* keep current state on auxiliary failure */
    }
  }
}
