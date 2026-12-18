import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-platform-localization',
  imports: [FormsModule, PagerComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformLocalization') }}</h1>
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
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }
      <section class="card">
        <h2>Language packs</h2>
        <p class="muted">
          Resources are stored per key and language. Saving a row updates the database and the
          locale XML file under App_Data/Localization.
        </p>
        <form (ngSubmit)="addLanguage()" class="form-grid">
          <label
            >Code<input name="langCode" [(ngModel)]="langCode" required placeholder="e.g. ar-SA"
          /></label>
          <label
            >Name<input name="langName" [(ngModel)]="langName" required placeholder="Arabic"
          /></label>
          <label
            >Native name<input name="langNative" [(ngModel)]="langNative" placeholder="العربية"
          /></label>
          <label class="check"
            ><input name="langRtl" type="checkbox" [(ngModel)]="langRtl" /> RTL</label
          >
          <div><button type="submit">Add language pack</button></div>
        </form>
        <div class="actions">
          @for (l of languages(); track l.code) {
            <span class="status-badge status-enabled"
              >{{ l.code }} — {{ l.name }} ({{ l.nativeName }})</span
            >
          }
        </div>
      </section>
      <section class="card">
        <h2>String resources</h2>
        <form (ngSubmit)="applySearch()" class="form-grid">
          <label
            >Search key / module / text<input
              name="platformLocSearch"
              [(ngModel)]="searchDraft"
              placeholder="e.g. nav.users"
          /></label>
          <div><button type="submit">Search</button></div>
        </form>
        <div class="table-wrap">
          <table class="paged-table">
            <thead>
              <tr>
                <th>Module</th>
                <th>Resource key</th>
                @for (l of languages(); track l.code) {
                  <th>{{ l.code }}</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (row of pagedRows(); track row.module + ':' + row.key) {
                <tr>
                  <td>{{ row.module }}</td>
                  <td>
                    <strong>{{ row.key }}</strong>
                  </td>
                  @for (l of languages(); track l.code) {
                    <td style="min-width: 240px">
                      <textarea
                        rows="2"
                        style="width:100%;padding:.4rem;border:1px solid var(--erp-input-border);border-radius:6px;background:var(--erp-surface);color:var(--erp-text)"
                        [name]="'loc-' + row.key + '-' + l.code"
                        [ngModel]="row.locales[l.code]?.text"
                        (ngModelChange)="setCell(row, l.code, $event)"
                      ></textarea>
                      <div class="actions" style="margin-top:.25rem">
                        <span class="tenant-cell-sub">{{
                          row.locales[l.code]?.status || 'Missing'
                        }}</span>
                        <button type="button" class="secondary" (click)="saveCell(row, l.code)">
                          Save
                        </button>
                      </div>
                    </td>
                  }
                </tr>
              } @empty {
                <tr>
                  <td [attr.colspan]="2 + languages().length" class="muted">
                    {{ i18n.t('common.noData') }}
                  </td>
                </tr>
              }
            </tbody>
          </table>
          <app-pager
            [page]="page()"
            [pageSize]="pageSize()"
            [totalCount]="filteredRows().length"
            (pageChange)="changePage($event)"
          />
        </div>
      </section>
    </div>
  `,
})
export class PlatformLocalizationComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(PlatformAdminService);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly languages = signal<any[]>([]);
  readonly rows = signal<any[]>([]);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  searchDraft = '';
  search = '';
  langCode = '';
  langName = '';
  langNative = '';
  langRtl = false;

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const matrix: any = await firstValueFrom(this.api.getPlatformLocalizationMatrix());
      this.languages.set(matrix?.languages ?? []);
      this.rows.set(
        (matrix?.rows ?? []).map((r: any) => ({ ...r, locales: { ...(r.locales ?? {}) } })),
      );
      this.page.set(1);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  applySearch(): void {
    this.search = this.searchDraft.trim().toLowerCase();
    this.page.set(1);
  }
  changePage(page: number): void {
    this.page.set(page);
  }
  filteredRows(): any[] {
    const term = this.search;
    if (!term) return this.rows();
    return this.rows().filter((r) => {
      const haystack = [
        r.module,
        r.key,
        ...Object.values(r.locales ?? {}).map((x: any) => x?.text ?? ''),
      ]
        .join(' ')
        .toLowerCase();
      return haystack.includes(term);
    });
  }
  pagedRows(): any[] {
    const rows = this.filteredRows();
    const start = (this.page() - 1) * this.pageSize();
    return rows.slice(start, start + this.pageSize());
  }

  setCell(row: any, locale: string, text: string): void {
    row.locales[locale] = { ...(row.locales[locale] ?? {}), text };
  }

  async saveCell(row: any, locale: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const res: any = await firstValueFrom(
        this.api.putPlatformLocalizationResource({
          module: row.module,
          key: row.key,
          locale,
          text: row.locales[locale]?.text ?? '',
        }),
      );
      row.locales[locale] = {
        id: res?.id,
        text: res?.text,
        status: res?.status ?? 'Published',
        version: res?.version,
      };
      this.message.set(`${row.module}:${row.key} [${locale}] saved and XML synchronized`);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async addLanguage(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.postPlatformLanguages({
          code: this.langCode,
          name: this.langName,
          nativeName: this.langNative || this.langName,
          isRtl: this.langRtl,
        }),
      );
      this.message.set(`Language pack ${this.langCode} added`);
      this.langCode = '';
      this.langName = '';
      this.langNative = '';
      this.langRtl = false;
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
