import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage, formatDhaka, initials } from './crm-format';

@Component({
  selector: 'app-crm-audit',
  imports: [RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/deals">{{ i18n.t('crm.deals') }}</a>
            <span aria-hidden="true">/</span>
            <a [routerLink]="['/crm/deals', dealId]">{{ dealId }}</a>
            @if (quotationId) {
              <span aria-hidden="true">/</span>
              <a [routerLink]="['/crm/deals', dealId, 'quotations', quotationId]">
                {{ i18n.t('crm.quotationWorkspace') }}
              </a>
            }
            <span aria-hidden="true">/</span>
            <span>{{ i18n.t('crm.auditTrail') }}</span>
          </nav>
          <span class="crm-eyebrow">{{ i18n.t('crm.workspace') }} · {{ i18n.t('crm.audit') }}</span>
          <h1>{{ i18n.t('crm.auditTrail') }}</h1>
          <p class="crm-hero-subtitle">
            {{
              quotationId ? i18n.t('crm.quotationAuditSubtitle') : i18n.t('crm.dealAuditSubtitle')
            }}
          </p>
        </div>
        <div class="crm-hero-actions">
          @if (quotationId) {
            <a
              class="crm-link-button"
              [routerLink]="['/crm/deals', dealId, 'quotations', quotationId]"
            >
              {{ i18n.t('crm.back') }}
            </a>
          } @else {
            <a class="crm-link-button" [routerLink]="['/crm/deals', dealId]">
              {{ i18n.t('crm.backToDeal') }}
            </a>
          }
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('crm.reload') }}
          </button>
        </div>
      </header>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }

      <section class="crm-card">
        <div class="crm-card-head">
          <div>
            <h2 class="crm-card-title">{{ i18n.t('crm.auditTrail') }}</h2>
            <p class="crm-card-subtitle">{{ items().length }} · {{ i18n.t('crm.audit') }}</p>
          </div>
        </div>
        @if (items().length) {
          <div class="crm-timeline">
            @for (a of items(); track a.id || $index) {
              <article class="crm-timeline-item">
                <span class="crm-timeline-dot" aria-hidden="true">{{
                  actorInitials(a.actorUserId)
                }}</span>
                <div class="crm-timeline-body">
                  <div class="crm-timeline-head">
                    <span class="crm-timeline-action">{{ a.action }}</span>
                    <span class="crm-timeline-time">{{ formatDate(a.occurredAtUtc) }}</span>
                  </div>
                  <p class="crm-timeline-meta">
                    {{ i18n.t('crm.actor') }}:
                    <code>{{ a.actorUserId || '-' }}</code>
                  </p>
                  @if (a.detailsJson) {
                    <details class="crm-expand-panel">
                      <summary>{{ i18n.t('crm.auditDetails') }}</summary>
                      <pre class="code-block">{{ a.detailsJson }}</pre>
                    </details>
                  }
                </div>
              </article>
            }
          </div>
        } @else if (!loading()) {
          <div class="crm-empty">
            <span class="crm-empty-icon" aria-hidden="true">◎</span>
            <p class="crm-empty-title">{{ i18n.t('crm.noData') }}</p>
            <p class="crm-empty-hint">{{ i18n.t('crm.auditEmpty') }}</p>
          </div>
        }
      </section>
    </div>
  `,
})
export class CrmAuditComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly route = inject(ActivatedRoute);
  readonly items = signal<any[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  dealId = '';
  quotationId = '';

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      this.dealId = params.get('id') ?? '';
      this.quotationId = params.get('quotationId') ?? '';
      void this.load();
    });
  }

  formatDate(value: any): string {
    return formatDhaka(value, this.i18n.locale());
  }

  actorInitials(value: any): string {
    return initials(String(value ?? 'system').slice(0, 8));
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const items = this.quotationId
        ? await firstValueFrom(this.crm.getQuotationAudit(this.quotationId))
        : await firstValueFrom(this.crm.getDealAudit(this.dealId));
      this.items.set(Array.isArray(items) ? items : []);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.loading.set(false);
    }
  }
}
