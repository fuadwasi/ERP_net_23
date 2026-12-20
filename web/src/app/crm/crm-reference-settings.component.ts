import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage } from './crm-format';

@Component({
  selector: 'app-crm-reference-settings',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/reference">{{ i18n.t('crm.reference') }}</a>
            <span aria-hidden="true">/</span>
            <span>{{ i18n.t('crm.settings') }}</span>
          </nav>
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.settings') }}</span
          >
          <h1>{{ i18n.t('crm.settings') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.settingsSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <a class="crm-link-button" routerLink="/crm/reference">
            {{ i18n.t('crm.referenceOverview') }}
          </a>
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
      @if (loading()) {
        <p class="muted">{{ i18n.t('crm.loading') }}</p>
      }
      <section class="crm-grid-2">
        <form (ngSubmit)="saveSettings()" class="crm-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.settings') }}</h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.settingsSubtitle') }}</p>
            </div>
          </div>
          <p class="crm-form-section">{{ i18n.t('crm.settingsApprovalGroup') }}</p>
          <div class="form-grid">
            <label
              >{{ i18n.t('crm.settingsThreshold') }}
              <input name="threshold" type="number" min="0" [(ngModel)]="threshold" />
            </label>
            <label class="check">
              <input name="allowSelfApproval" type="checkbox" [(ngModel)]="allowSelfApproval" />
              {{ i18n.t('crm.settingsSelfApproval') }}
            </label>
          </div>
          <p class="crm-form-section">{{ i18n.t('crm.settingsValidityGroup') }}</p>
          <div class="form-grid">
            <label
              >{{ i18n.t('crm.settingsValidity') }}
              <input name="validityDays" type="number" min="1" [(ngModel)]="validityDays" />
            </label>
            <label
              >{{ i18n.t('crm.settingsExpiringDays') }}
              <input name="expiringSoonDays" type="number" min="1" [(ngModel)]="expiringSoonDays" />
            </label>
          </div>
          <p class="crm-form-section">{{ i18n.t('crm.settingsDocumentGroup') }}</p>
          <div class="form-grid">
            <label
              >{{ i18n.t('crm.settingsLifetimeDays') }}
              <input name="idempotencyDays" type="number" min="1" [(ngModel)]="idempotencyDays" />
            </label>
            <label
              >{{ i18n.t('crm.settingsTerms') }}
              <textarea name="pdfTermsText" [(ngModel)]="pdfTermsText" rows="4"></textarea>
            </label>
          </div>
          <div class="crm-form-actions">
            <button type="submit">{{ i18n.t('crm.saveSettings') }}</button>
          </div>
        </form>
        <aside class="crm-side-stack">
          <section class="crm-card">
            <div class="crm-card-head">
              <h2 class="crm-card-title">{{ i18n.t('crm.settingsInfoTitle') }}</h2>
            </div>
            <div class="crm-info-box">
              <strong>{{ i18n.t('crm.settings') }}</strong>
              {{ i18n.t('crm.settingsInfoText') }}
            </div>
          </section>
          <section class="crm-card">
            <div class="crm-card-head">
              <h2 class="crm-card-title">{{ i18n.t('crm.settingsApprovalGroup') }}</h2>
            </div>
            <p class="crm-card-subtitle">
              {{ i18n.t('crm.settingsThreshold') }}: {{ threshold ?? '-' }}
            </p>
            <p class="crm-card-subtitle">
              {{ i18n.t('crm.settingsValidity') }}: {{ validityDays ?? '-' }}
            </p>
            <p class="crm-card-subtitle">
              {{ i18n.t('crm.settingsExpiringDays') }}: {{ expiringSoonDays ?? '-' }}
            </p>
          </section>
        </aside>
      </section>
    </div>
  `,
})
export class CrmReferenceSettingsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  threshold: number | null = 100000;
  validityDays: number | null = 15;
  expiringSoonDays: number | null = 3;
  idempotencyDays: number | null = 30;
  pdfTermsText = '';
  allowSelfApproval = false;

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const settings: any = await firstValueFrom(this.crm.getSettings());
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
}
