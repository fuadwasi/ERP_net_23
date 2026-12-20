import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import {
  errorMessage,
  formatDhaka,
  formatLakh,
  initials,
  statusKey,
  statusTone,
} from './crm-format';

@Component({
  selector: 'app-crm-approvals',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.workflow') }}</span
          >
          <h1>{{ i18n.t('crm.approvals') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.approvalsSubtitle') }}</p>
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

      <section class="crm-metric-grid" aria-label="Approval queue metrics">
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.pendingQueue') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">!</span>
          </div>
          <div class="crm-metric-value">{{ pending().length }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.approvals') }}</p>
        </article>
        <article class="crm-metric">
          <div class="crm-metric-top">
            <span class="crm-metric-label">{{ i18n.t('crm.pendingValue') }}</span>
            <span class="crm-metric-icon" aria-hidden="true">৳</span>
          </div>
          <div class="crm-metric-value">{{ formatLakh(pendingTotal()) }}</div>
          <p class="crm-metric-hint">{{ i18n.t('crm.total') }}</p>
        </article>
      </section>

      <section class="crm-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.decisionNote') }}</h2>
            <p class="crm-card-subtitle">{{ i18n.t('crm.decisionNoteHint') }}</p>
          </div>
        </div>
        <label
          >{{ i18n.t('crm.decisionNote') }}
          <textarea
            name="approvalComment"
            [(ngModel)]="comment"
            [attr.placeholder]="i18n.t('crm.decisionNoteHint')"
          ></textarea>
        </label>
      </section>

      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }

      @if (!pending().length) {
        <div class="crm-empty">
          <span class="crm-empty-icon" aria-hidden="true">✓</span>
          <p class="crm-empty-title">{{ i18n.t('crm.noPendingApprovals') }}</p>
          <p class="crm-empty-hint">{{ i18n.t('crm.noPendingApprovalsHint') }}</p>
        </div>
      } @else {
        <section class="crm-approval-list">
          @for (q of pending(); track q.id) {
            <article class="crm-approval-card">
              <div class="crm-approval-head">
                <div class="crm-approval-title">
                  <span class="crm-avatar" aria-hidden="true">{{ initials(q.customerName) }}</span>
                  <div class="crm-entity-text">
                    <h2>{{ q.dealNumber }}</h2>
                    <div class="crm-approval-meta">
                      <span>{{ q.customerName }}</span>
                      <span>·</span>
                      <span>{{ i18n.t('crm.versionShort') }}{{ q.versionNumber }}</span>
                      @if (q.status) {
                        <span class="crm-badge crm-badge-{{ badgeTone(q.status) }}">
                          {{ statusLabel(q.status) }}
                        </span>
                      }
                      @if (q.approvalStatus) {
                        <span class="crm-badge crm-badge-{{ badgeTone(q.approvalStatus) }}">
                          {{ statusLabel(q.approvalStatus) }}
                        </span>
                      }
                      @if (q.createdAtUtc || q.createdAt) {
                        <span>{{ formatDate(q.createdAtUtc || q.createdAt) }}</span>
                      }
                    </div>
                  </div>
                </div>
                <div class="crm-approval-amount">
                  <span class="crm-metric-label">{{ i18n.t('crm.total') }}</span>
                  <span class="crm-amount">{{ formatLakh(q.totalAmount) }}</span>
                </div>
              </div>

              <div class="crm-timeline-head" style="margin-top: 0.75rem">
                <div class="crm-table-actions">
                  <button type="button" class="secondary" (click)="loadLines(q.id)">
                    {{ expanded() === q.id ? i18n.t('crm.hideLines') : i18n.t('crm.viewLines') }}
                  </button>
                  <a
                    class="crm-link-button"
                    [routerLink]="['/crm/deals', q.dealId, 'quotations', q.id]"
                  >
                    {{ i18n.t('crm.viewQuotation') }}
                  </a>
                </div>
                <div class="crm-table-actions">
                  <button type="button" (click)="approve(q)">{{ i18n.t('crm.approve') }}</button>
                  <button type="button" class="danger" (click)="reject(q)">
                    {{ i18n.t('crm.rejectApproval') }}
                  </button>
                </div>
              </div>

              @if (expanded() === q.id) {
                <div class="crm-expand-panel crm-table-card">
                  <div class="table-wrap">
                    <table>
                      <thead>
                        <tr>
                          <th>{{ i18n.t('crm.product') }}</th>
                          <th>{{ i18n.t('crm.quantity') }}</th>
                          <th>{{ i18n.t('crm.unitPrice') }}</th>
                          <th>{{ i18n.t('crm.lineTotal') }}</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (l of lines(); track l.id) {
                          <tr>
                            <td>{{ l.productNameSnapshot }}</td>
                            <td>{{ l.quantity }}</td>
                            <td class="crm-amount">{{ formatLakh(l.unitPriceSnapshot) }}</td>
                            <td class="crm-amount">{{ formatLakh(l.lineTotal) }}</td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="4" class="muted">{{ i18n.t('crm.noData') }}</td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              }
            </article>
          }
        </section>
      }
    </div>
  `,
})
export class CrmApprovalsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly pending = signal<any[]>([]);
  readonly lines = signal<any[]>([]);
  readonly expanded = signal<string | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  comment = '';

  ngOnInit(): void {
    void this.load();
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

  pendingTotal(): number {
    return this.pending().reduce((sum, item) => sum + Number(item?.totalAmount ?? 0), 0);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const items = await firstValueFrom(this.crm.getPendingApprovals());
      this.pending.set(Array.isArray(items) ? items : []);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }

  async loadLines(id: string): Promise<void> {
    this.error.set('');
    try {
      if (this.expanded() === id) {
        this.expanded.set(null);
        return;
      }
      const q = await firstValueFrom(this.crm.getQuotation(id));
      this.lines.set(q?.lines ?? []);
      this.expanded.set(id);
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async approve(q: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.crm.approve(
          q.id,
          { comment: this.comment, expectedContentHash: q.contentHash },
          this.key(),
        ),
      );
      this.message.set(this.i18n.t('crm.success'));
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  async reject(q: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.crm.rejectApproval(q.id, { comment: this.comment }));
      this.message.set(this.i18n.t('crm.success'));
      await this.load();
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  private key(): string {
    return (globalThis.crypto as any)?.randomUUID?.() ?? String(Date.now()) + Math.random();
  }
}
