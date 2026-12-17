import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { ConfigurationService } from './proxy/api/configuration.service';

@Component({
  selector: 'app-platform-configuration',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformConfig') }}</h1>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="success" role="status">{{ message() }}</p> }
      <section class="card">
        <p class="muted">Global configuration is managed through platform configuration definitions and environment-backed security settings.</p>
        <form (ngSubmit)="savePlatformConfig()">
          <div class="form-grid">
            <label>{{ i18n.t('common.key') }}<input name="platformConfigKey" [(ngModel)]="platformConfigKey" /></label>
            <label>{{ i18n.t('common.value') }}<input name="platformConfigValue" [(ngModel)]="platformConfigValue" /></label>
          </div>
          <button type="submit">Save global config</button>
        </form>
      </section>
    </div>
  `,
})
export class PlatformConfigurationComponent {
  readonly i18n = inject(I18nService);
  private readonly configurationProxy = inject(ConfigurationService);
  readonly error = signal('');
  readonly message = signal('');
  platformConfigKey = 'Pagination:DefaultPageSize';
  platformConfigValue = '20';

  async savePlatformConfig(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.configurationProxy.putConfigValues({
          key: this.platformConfigKey,
          scope: 'Platform',
          scopeReference: '',
          value: this.platformConfigValue,
        }),
      );
      this.message.set('Global configuration saved');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
