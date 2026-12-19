import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { IntegrationsService } from './proxy/api/integrations.service';

@Component({
  selector: 'app-global-search',
  imports: [FormsModule],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>Global Search</h1>
      </header>
      <section class="card">
        <form (ngSubmit)="search()" class="form-grid">
          <label
            >Search users, departments, documents, legal rules
            <input
              name="globalSearchQuery"
              [(ngModel)]="query"
              placeholder="e.g. Dhaka, user, leave"
              required
            />
          </label>
          <div><button type="submit">Search</button></div>
        </form>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        @if (loading()) {
          <p class="muted">{{ i18n.t('common.loading') }}</p>
        }
        @if (!loading() && searched()) {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Type</th>
                  <th>Title</th>
                  <th>Details</th>
                  <th>ID</th>
                </tr>
              </thead>
              <tbody>
                @for (h of hits(); track h.type + ':' + h.id) {
                  <tr>
                    <td>
                      <span class="status-badge status-pending">{{ h.type }}</span>
                    </td>
                    <td>
                      <strong>{{ h.title }}</strong>
                    </td>
                    <td>{{ h.subtitle || '-' }}</td>
                    <td>
                      <code style="font-size:.72rem">{{ h.id }}</code>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="4" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>
    </div>
  `,
})
export class GlobalSearchComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly integrations = inject(IntegrationsService);
  readonly hits = signal<any[]>([]);
  readonly error = signal('');
  readonly loading = signal(false);
  readonly searched = signal(false);
  query = '';

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      const q = params.get('q') ?? '';
      this.query = q;
      if (q.trim()) void this.search();
    });
  }

  async search(): Promise<void> {
    const q = this.query.trim();
    if (!q) {
      this.hits.set([]);
      return;
    }
    this.loading.set(true);
    this.error.set('');
    this.searched.set(false);
    try {
      const result: any = await firstValueFrom(this.integrations.getSearch(q, 20));
      this.hits.set(Array.isArray(result) ? result : (result?.items ?? []));
      this.searched.set(true);
      void this.router.navigate([], { queryParams: { q }, replaceUrl: true });
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
      this.hits.set([]);
    } finally {
      this.loading.set(false);
    }
  }
}
