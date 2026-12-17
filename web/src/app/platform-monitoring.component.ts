import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-platform-monitoring',
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformMonitoring') }}</h1>
        <button type="button" class="secondary" (click)="loadMonitoring()">{{ i18n.t('common.refresh') }}</button>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      <section class="card">
        <pre class="code-block">{{ monitoring() }}</pre>
      </section>
    </div>
  `,
})
export class PlatformMonitoringComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  readonly error = signal('');
  readonly monitoring = signal('');

  async ngOnInit(): Promise<void> {
    await this.loadMonitoring();
  }

  async loadMonitoring(): Promise<void> {
    this.error.set('');
    try {
      const [health, metrics] = await Promise.all([
        this.api.getRoot('/health/ready'),
        this.api.getRoot('/metrics'),
      ]);
      this.monitoring.set(JSON.stringify({ health, metrics }, null, 2));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
