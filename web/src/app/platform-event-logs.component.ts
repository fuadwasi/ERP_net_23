import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { ApiService } from './api.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-platform-event-logs',
  imports: [RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>Event Logs</h1>
        <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      <section class="card">
        <p class="muted">Global issues (TenantId empty) are visible to the Platform Admin. Tenant-specific entries are visible to that tenant's admin only.</p>
        <div class="table-wrap">
          <table class="paged-table">
            <thead><tr><th>Time (UTC)</th><th>Scope</th><th>Severity</th><th>Source</th><th>Event</th><th>Message</th><th>Correlation</th><th>Details</th><th>Actions</th></tr></thead>
            <tbody>
              @for (l of logs(); track l.id) {
                <tr>
                  <td>{{ l.occurredAtUtc }}</td>
                  <td><span class="status-badge" [class.status-pending]="l.isGlobal" [class.status-active]="!l.isGlobal">{{ l.isGlobal ? 'Global' : 'Tenant' }}</span></td>
                  <td><span class="status-badge" [class.status-failed]="l.severity === 'Error'" [class.status-suspended]="l.severity === 'Warning'">{{ l.severity }}</span></td>
                  <td>{{ l.source }}</td>
                  <td>{{ l.eventType }}</td>
                  <td>{{ l.message }}</td>
                  <td>{{ l.correlationId || '-' }}</td>
                  <td style="max-width: 320px; word-break: break-word"><code style="font-size: .75rem">{{ l.detailsJson }}</code></td>
                  <td><a [routerLink]="apiService.user()?.isPlatformAdmin ? ['/platform/event-logs', l.id] : ['/event-logs', l.id]"><button type="button" class="secondary">View</button></a></td>
                </tr>
              } @empty {
                <tr><td colspan="9" class="muted">{{ i18n.t('common.noData') }}</td></tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    </div>
  `,
})
export class PlatformEventLogsComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(PlatformAdminService);
  readonly apiService = inject(ApiService);
  readonly error = signal('');
  readonly logs = signal<any[]>([]);

  async ngOnInit(): Promise<void> { await this.load(); }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const result: any = this.apiService.user()?.isPlatformAdmin
        ? await firstValueFrom(this.api.getPlatformEventLogs(500))
        : await firstValueFrom(this.api.getTenantEventLogs(500));
      this.logs.set(Array.isArray(result) ? result : []);
    } catch (e) { this.error.set(e instanceof Error ? e.message : String(e)); }
  }
}
