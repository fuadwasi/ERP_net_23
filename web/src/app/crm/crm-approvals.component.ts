import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, formatLakh } from './crm-format';

@Component({
  selector: 'app-crm-approvals',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('crm.approvals') }}</h1>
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
        <h2>{{ i18n.t('crm.approvals') }}</h2>
        <div class="form-grid">
          <label>{{ i18n.t('crm.comment') }}<input name="comment" [(ngModel)]="comment" /></label>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ i18n.t('crm.dealNumber') }}</th>
                <th>{{ i18n.t('crm.customer') }}</th>
                <th>{{ i18n.t('crm.version') }}</th>
                <th>{{ i18n.t('crm.total') }}</th>
                <th>{{ i18n.t('crm.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (q of pending(); track q.id) {
                <tr>
                  <td>{{ q.dealNumber }}</td>
                  <td>{{ q.customerName }}</td>
                  <td>{{ q.versionNumber }}</td>
                  <td>{{ formatLakh(q.totalAmount) }}</td>
                  <td class="actions">
                    <button type="button" class="secondary" (click)="loadLines(q.id)">
                      {{ i18n.t('crm.lines') }}
                    </button>
                    <button type="button" (click)="approve(q)">{{ i18n.t('crm.approve') }}</button>
                    <button type="button" class="danger" (click)="reject(q)">
                      {{ i18n.t('crm.rejectApproval') }}
                    </button>
                  </td>
                </tr>
                @if (expanded() === q.id) {
                  <tr>
                    <td colspan="5">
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
                              <td>{{ formatLakh(l.unitPriceSnapshot) }}</td>
                              <td>{{ formatLakh(l.lineTotal) }}</td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </td>
                  </tr>
                }
              } @empty {
                <tr>
                  <td colspan="5" class="muted">{{ i18n.t('crm.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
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
      const q = await firstValueFrom(this.crm.getQuotation(id));
      this.lines.set(q?.lines ?? []);
      this.expanded.set(this.expanded() === id ? null : id);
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
