import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';

interface Sample {
  at: number;
  queueDepth: number;
  deadLetter: number;
  sent: number;
  failed: number;
  apiTotal: number;
  cacheHits: number;
  cacheMisses: number;
}

@Component({
  selector: 'app-platform-monitoring',
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformMonitoring') }}</h1>
        <button type="button" class="secondary" (click)="loadMonitoring()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (health(); as h) {
        <div class="kpi-grid">
          <article class="kpi">
            <div class="kpi-label">Service status</div>
            <div class="kpi-value">
              <span
                class="status-badge"
                [class.status-active]="h.status === 'ready'"
                [class.status-failed]="h.status !== 'ready'"
                >{{ h.status }}</span
              >
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Database</div>
            <div class="kpi-value">{{ h.database ? 'Connected' : 'Unavailable' }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Queue depth</div>
            <div class="kpi-value">{{ metrics()?.queue?.queueDepth ?? 0 }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Dead letters</div>
            <div class="kpi-value">{{ metrics()?.queue?.deadLetterCount ?? 0 }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Dispatcher heartbeat</div>
            <div class="kpi-value" style="font-size: 1rem">
              {{ h.dispatcher?.heartbeatFresh ? 'Fresh' : 'Stale' }} /
              {{ h.dispatcher?.intervalSeconds ?? 0 }}s
            </div>
          </article>
          <article class="kpi">
            <div class="kpi-label">API requests (total)</div>
            <div class="kpi-value">{{ apiTotal() }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Cache hit ratio</div>
            <div class="kpi-value">{{ cacheHitRatio() }}%</div>
          </article>
        </div>
      }

      <div class="chart-grid">
        <section class="card chart-card">
          <h2>Email queue depth</h2>
          <p class="muted">Latest {{ samples().length }} samples (auto-refresh every 10s)</p>
          <svg viewBox="0 0 400 180" role="img" aria-label="Email queue depth chart">
            <polyline
              [attr.points]="linePoints(queueValues())"
              fill="none"
              stroke="var(--erp-primary)"
              stroke-width="3"
              stroke-linejoin="round"
              stroke-linecap="round"
            />
            <line x1="0" y1="170" x2="400" y2="170" stroke="var(--erp-border)" stroke-width="1" />
          </svg>
          <div class="chart-legend">
            <span>Current: {{ latest()?.queueDepth ?? 0 }}</span
            ><span>Dead letters: {{ latest()?.deadLetter ?? 0 }}</span>
          </div>
        </section>

        <section class="card chart-card">
          <h2>Email delivery counters</h2>
          <p class="muted">Sent vs failed totals</p>
          <svg viewBox="0 0 400 180" role="img" aria-label="Email sent and failed chart">
            <polyline
              [attr.points]="linePoints(sentValues())"
              fill="none"
              stroke="var(--erp-success)"
              stroke-width="3"
              stroke-linejoin="round"
            />
            <polyline
              [attr.points]="linePoints(failedValues())"
              fill="none"
              stroke="var(--erp-danger)"
              stroke-width="3"
              stroke-linejoin="round"
            />
            <line x1="0" y1="170" x2="400" y2="170" stroke="var(--erp-border)" stroke-width="1" />
          </svg>
          <div class="chart-legend">
            <span style="color: var(--erp-success)"
              >Sent: {{ metrics()?.queue?.totalSent ?? 0 }}</span
            ><span style="color: var(--erp-danger)"
              >Failed: {{ metrics()?.queue?.totalFailed ?? 0 }}</span
            >
          </div>
        </section>

        <section class="card chart-card">
          <h2>API request counter</h2>
          <p class="muted">Total recorded API counters</p>
          <svg viewBox="0 0 400 180" role="img" aria-label="API requests chart">
            <polyline
              [attr.points]="linePoints(apiValues())"
              fill="none"
              stroke="var(--erp-accent)"
              stroke-width="3"
              stroke-linejoin="round"
            />
            <line x1="0" y1="170" x2="400" y2="170" stroke="var(--erp-border)" stroke-width="1" />
          </svg>
          <div class="chart-legend">
            <span>Total: {{ apiTotal() }}</span>
          </div>
        </section>

        <section class="card chart-card">
          <h2>Cache hit / miss</h2>
          <p class="muted">Tenant-safe cache counters</p>
          <svg viewBox="0 0 400 180" role="img" aria-label="Cache hit and miss chart">
            <polyline
              [attr.points]="linePoints(cacheHitValues())"
              fill="none"
              stroke="var(--erp-primary)"
              stroke-width="3"
              stroke-linejoin="round"
            />
            <polyline
              [attr.points]="linePoints(cacheMissValues())"
              fill="none"
              stroke="var(--erp-muted)"
              stroke-width="3"
              stroke-linejoin="round"
            />
            <line x1="0" y1="170" x2="400" y2="170" stroke="var(--erp-border)" stroke-width="1" />
          </svg>
          <div class="chart-legend">
            <span>Hits: {{ cacheHits() }}</span
            ><span>Misses: {{ cacheMisses() }}</span>
          </div>
        </section>
      </div>

      <section class="card" style="margin-top: 1rem">
        <h2>Raw monitoring payload</h2>
        <details>
          <summary class="muted">Show JSON for diagnostics</summary>
          <pre class="code-block">{{ monitoring() }}</pre>
        </details>
      </section>
    </div>
  `,
})
export class PlatformMonitoringComponent implements OnInit, OnDestroy {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  readonly error = signal('');
  readonly health = signal<any>(null);
  readonly metrics = signal<any>(null);
  readonly monitoring = signal('');
  readonly samples = signal<Sample[]>([]);
  readonly latest = signal<Sample | null>(null);
  private timer: any = null;

  async ngOnInit(): Promise<void> {
    await this.loadMonitoring();
    this.timer = setInterval(() => void this.loadMonitoring(true), 10000);
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }

  async loadMonitoring(background = false): Promise<void> {
    if (!background) this.error.set('');
    try {
      const [health, rawMetrics] = await Promise.all([
        this.api.getRoot('/health/ready'),
        this.api.getRoot('/metrics'),
      ]);
      const metrics = rawMetrics as any;
      this.health.set(health);
      this.metrics.set(metrics);
      this.monitoring.set(JSON.stringify({ health, metrics }, null, 2));
      const apiSnapshot = (metrics?.api ?? {}) as Record<string, number>;
      const cacheSnapshot = (metrics?.cache ?? {}) as Record<string, number>;
      const sum = (obj: Record<string, number>, match: (k: string) => boolean) =>
        Object.entries(obj).reduce(
          (total, [key, value]) => total + (match(key) ? Number(value) || 0 : 0),
          0,
        );
      const cacheHits = sum(
        cacheSnapshot,
        (k) => k.toLowerCase().includes('hit') && !k.toLowerCase().includes('miss'),
      );
      const cacheMisses = sum(cacheSnapshot, (k) => k.toLowerCase().includes('miss'));
      const sample: Sample = {
        at: Date.now(),
        queueDepth: Number(metrics?.queue?.queueDepth ?? 0),
        deadLetter: Number(metrics?.queue?.deadLetterCount ?? 0),
        sent: Number(metrics?.queue?.totalSent ?? 0),
        failed: Number(metrics?.queue?.totalFailed ?? 0),
        apiTotal: sum(apiSnapshot, () => true),
        cacheHits,
        cacheMisses,
      };
      this.samples.update((items) => [...items.slice(-23), sample]);
      this.latest.set(sample);
    } catch (e) {
      if (!background) this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  apiTotal(): number {
    return this.latest()?.apiTotal ?? 0;
  }
  cacheHits(): number {
    return this.latest()?.cacheHits ?? 0;
  }
  cacheMisses(): number {
    return this.latest()?.cacheMisses ?? 0;
  }
  cacheHitRatio(): number {
    const hits = this.cacheHits();
    const total = hits + this.cacheMisses();
    return total === 0 ? 0 : Math.round((hits / total) * 100);
  }
  queueValues(): number[] {
    return this.samples().map((s) => s.queueDepth);
  }
  sentValues(): number[] {
    return this.samples().map((s) => s.sent);
  }
  failedValues(): number[] {
    return this.samples().map((s) => s.failed);
  }
  apiValues(): number[] {
    return this.samples().map((s) => s.apiTotal);
  }
  cacheHitValues(): number[] {
    return this.samples().map((s) => s.cacheHits);
  }
  cacheMissValues(): number[] {
    return this.samples().map((s) => s.cacheMisses);
  }

  linePoints(values: number[]): string {
    if (!values.length) return '';
    const width = 400;
    const height = 160;
    const min = Math.min(...values);
    const max = Math.max(...values);
    const range = max - min || 1;
    const step = values.length > 1 ? width / (values.length - 1) : width;
    return values
      .map((value, index) => {
        const x = values.length === 1 ? width / 2 : index * step;
        const y = 170 - ((value - min) / range) * height;
        return `${x.toFixed(1)},${y.toFixed(1)}`;
      })
      .join(' ');
  }
}
