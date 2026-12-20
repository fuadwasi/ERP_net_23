import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from '../i18n.service';
import { BulkService } from '../proxy/api/bulk.service';
import { CrmService } from '../proxy/api/crm.service';
import { errorMessage } from './crm-format';

@Component({
  selector: 'app-crm-import',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content crm-page">
      <header class="crm-hero">
        <div class="crm-hero-main">
          <nav class="crm-breadcrumbs" aria-label="Breadcrumb">
            <a routerLink="/crm/reference">{{ i18n.t('crm.reference') }}</a>
            <span aria-hidden="true">/</span>
            <span>{{ i18n.t('crm.importCardTitle') }}</span>
          </nav>
          <span class="crm-eyebrow"
            >{{ i18n.t('crm.reference') }} · {{ i18n.t('crm.bulkImport') }}</span
          >
          <h1>{{ i18n.t('crm.importCardTitle') }}</h1>
          <p class="crm-hero-subtitle">{{ i18n.t('crm.importSubtitle') }}</p>
        </div>
        <div class="crm-hero-actions">
          <a class="crm-link-button" routerLink="/crm/reference">
            {{ i18n.t('crm.referenceOverview') }}
          </a>
        </div>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      <section class="crm-grid-even">
        <article class="crm-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.bulkImport') }}</h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.importCardHint') }}</p>
            </div>
          </div>
          <div class="crm-form-panel">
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
                >{{ i18n.t('crm.file') }}
                <input name="crmImportFile" type="file" (change)="onImportFileSelected($event)" />
                <span class="crm-field-hint">{{
                  importFile?.name || i18n.t('crm.noFileSelected')
                }}</span>
              </label>
              <label
                >{{ i18n.t('crm.idempotencyKey') }}
                <input name="crmImportKey" [(ngModel)]="importIdempotencyKey" />
              </label>
              <label class="check">
                <input name="crmImportDryRun" type="checkbox" [(ngModel)]="importDryRun" />
                {{ i18n.t('crm.dryRun') }}
              </label>
            </div>
            <div class="crm-form-actions">
              <button type="button" (click)="runImport()">{{ i18n.t('crm.import') }}</button>
            </div>
          </div>
          @if (importResult) {
            <div class="crm-info-box" style="margin-top: 0.75rem">
              <strong>{{ i18n.t('crm.importResult') }}</strong>
              <pre class="code-block">{{ importResult }}</pre>
            </div>
          }
        </article>

        <article class="crm-card">
          <div class="crm-card-head">
            <div>
              <h2 class="crm-card-title">{{ i18n.t('crm.demoCardTitle') }}</h2>
              <p class="crm-card-subtitle">{{ i18n.t('crm.demoCardHint') }}</p>
            </div>
          </div>
          <div class="crm-warning-box" style="margin-bottom: 0.75rem">
            {{ i18n.t('crm.demoWarning') }}
          </div>
          <div class="crm-form-panel">
            <div class="form-grid">
              <label
                >{{ i18n.t('crm.demoProfile') }}
                <select name="demoProfile" [(ngModel)]="demoProfile">
                  <option value="AcmeScenario">AcmeScenario</option>
                  <option value="BulkVolume">BulkVolume</option>
                  <option value="Both">Both</option>
                </select>
              </label>
            </div>
            <div class="crm-form-actions">
              <button type="button" class="secondary" (click)="seedDemo()">
                {{ i18n.t('crm.seedDemo') }}
              </button>
            </div>
          </div>
        </article>
      </section>
    </div>
  `,
})
export class CrmImportComponent {
  readonly i18n = inject(I18nService);
  private readonly crm = inject(CrmService);
  private readonly bulk = inject(BulkService);
  readonly error = signal('');
  readonly message = signal('');
  importType = 'crm-customers';
  importDryRun = true;
  importIdempotencyKey = '';
  importResult = '';
  importFile: File | null = null;
  demoProfile = 'AcmeScenario';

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
    } catch (e) {
      this.error.set(errorMessage(e));
    }
  }

  seedDemo(): Promise<void> {
    return this.run(() => firstValueFrom(this.crm.postDemoData(this.demoProfile, false)));
  }
}
