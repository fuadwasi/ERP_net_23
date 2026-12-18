import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-platform-event-log-detail',
  imports: [RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>System Log Details</h1>
        <div class="actions">
          <a [routerLink]="isPlatform() ? '/platform/event-logs' : '/event-logs'"
            ><button type="button" class="secondary">Back to event logs</button></a
          >
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
        </div>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (log(); as l) {
        <div class="kpi-grid">
          <article class="kpi">
            <div class="kpi-label">Severity</div>
            <div class="kpi-value">
              <span
                class="status-badge"
                [class.status-failed]="l.severity === 'Error'"
                [class.status-suspended]="l.severity === 'Warning'"
                [class.status-active]="l.severity === 'Info'"
                >{{ l.severity }}</span
              >
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Scope</div>
            <div class="kpi-value" style="font-size:1rem">
              <span
                class="status-badge"
                [class.status-pending]="l.isGlobal"
                [class.status-active]="!l.isGlobal"
                >{{ l.isGlobal ? 'Global (Platform)' : 'Tenant' }}</span
              >
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Source</div>
            <div class="kpi-value" style="font-size:1.1rem">{{ l.source }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Occurred (UTC)</div>
            <div class="kpi-value" style="font-size:.95rem">{{ l.occurredAtUtc }}</div>
          </article>
        </div>
        <section class="card">
          <h2>Log information</h2>
          <div class="form-grid">
            <div><strong>Event type:</strong> {{ l.eventType }}</div>
            <div><strong>Correlation ID:</strong> {{ l.correlationId || '-' }}</div>
            <div><strong>Tenant ID:</strong> {{ l.tenantId || 'Global' }}</div>
            <div><strong>User ID:</strong> {{ l.userId || '-' }}</div>
            <div><strong>IP address:</strong> {{ l.ipAddress || '-' }}</div>
            <div><strong>Log ID:</strong> {{ l.id }}</div>
          </div>
          <h3>Message</h3>
          <p style="white-space: pre-wrap">{{ l.message }}</p>
        </section>
        <section class="card">
          <h2>Details (JSON)</h2>
          <pre class="code-block">{{ prettyDetails() }}</pre>
        </section>
      } @else if (!error()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }
    </div>
  `,
})
export class PlatformEventLogDetailComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PlatformAdminService);
  private readonly apiService = inject(ApiService);
  readonly error = signal('');
  readonly log = signal<any>(null);

  isPlatform(): boolean {
    return !!this.apiService.user()?.isPlatformAdmin;
  }
  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const id = this.route.snapshot.paramMap.get('id') ?? '';
      const result: any = this.isPlatform()
        ? await firstValueFrom(this.api.getPlatformEventLog(id))
        : await firstValueFrom(this.api.getTenantEventLog(id));
      this.log.set(result);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  prettyDetails(): string {
    const raw = this.log()?.detailsJson;
    if (!raw) return '{}';
    try {
      return JSON.stringify(JSON.parse(raw), null, 2);
    } catch {
      return raw;
    }
  }
}
