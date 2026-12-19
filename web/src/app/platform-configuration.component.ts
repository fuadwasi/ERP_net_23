import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { ConfigurationService } from './proxy/api/configuration.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';
import { ERP_THEMES, ThemeService } from './theme.service';
import { PagedApiService } from './paged-api.service';
import { TableBarComponent } from './table-bar.component';

@Component({
  selector: 'app-platform-configuration',
  imports: [FormsModule, TableBarComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformConfig') }}</h1>
        <div class="actions">
          <button type="button" (click)="saveAll()" [disabled]="!hasChanges()">
            Save all changes
          </button>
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
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }

      <section class="card">
        <h2>Platform admin MFA login codes</h2>
        <p class="muted">
          These testing/login MFA codes are stored hashed. At least one active code must remain;
          removing codes is blocked when only one remains.
        </p>
        <form (ngSubmit)="addMfaCode()" class="form-grid">
          <label
            >6-digit code<input
              name="newMfaCode"
              [(ngModel)]="newMfaCode"
              inputmode="numeric"
              maxlength="6"
              required
          /></label>
          <label
            >Label<input
              name="newMfaLabel"
              [(ngModel)]="newMfaLabel"
              placeholder="e.g. On-call test code"
          /></label>
          <div><button type="submit">Add MFA code</button></div>
        </form>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Label</th>
                <th>Created (UTC)</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (c of mfaCodes(); track c.id) {
                <tr>
                  <td>{{ c.label }}</td>
                  <td>{{ c.createdAtUtc }}</td>
                  <td>
                    <button type="button" class="danger" (click)="removeMfaCode(c)">Remove</button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="3" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="card">
        <h2>UI theme</h2>
        <p class="muted">
          Choose the color palette for the console. The selection is stored in platform
          configuration and applied to all users; local changes are cached in the browser.
        </p>
        <div class="theme-swatches">
          @for (theme of themes; track theme.id) {
            <button
              type="button"
              class="theme-swatch"
              [class.selected]="selectedTheme() === theme.id"
              (click)="selectTheme(theme.id)"
            >
              <span class="theme-dots">
                @for (color of theme.swatches; track color) {
                  <i [style.background]="color"></i>
                }
              </span>
              <span>{{ theme.label }}</span>
            </button>
          }
        </div>
        <p class="form-hint">Current theme: {{ selectedTheme() }}</p>
      </section>

      <section class="card">
        <h2>Platform configuration values</h2>
        <p class="muted">
          Edit a value and save that row, or change several rows and use “Save all changes”.
          Modified rows are highlighted.
        </p>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Key</th>
                <th>Type</th>
                <th>Default</th>
                <th>Platform value</th>
                <th>Source / version</th>
                <th>{{ i18n.t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track row.key) {
                <tr [class.modified-row]="isModified(row)">
                  <td>
                    <strong>{{ friendlyName(row) }}</strong>
                    <div class="tenant-cell-sub">
                      {{ friendlyDescription(row) }}
                      <code style="font-size:.7rem">{{ row.key }}</code>
                    </div>
                  </td>
                  <td>{{ row.dataType }}</td>
                  <td>{{ row.defaultValue }}</td>
                  <td>
                    @if (row.dataType.toLowerCase() === 'bool') {
                      <select [name]="'cfg-' + row.key" [(ngModel)]="row.value">
                        <option value="true">true</option>
                        <option value="false">false</option>
                      </select>
                    } @else {
                      <input [name]="'cfg-' + row.key" [(ngModel)]="row.value" />
                    }
                  </td>
                  <td>{{ row.sourceScope }} v{{ row.version }}</td>
                  <td class="actions">
                    <button
                      type="button"
                      class="secondary"
                      [disabled]="!isModified(row)"
                      (click)="saveRow(row)"
                    >
                      Save
                    </button>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
                </tr>
              }
            </tbody>
          </table>
          <app-table-bar
            tableKey="platform-config"
            label="Platform configuration"
            [search]="searchDraft"
            [sortBy]="sortBy"
            [sortDir]="sortDir"
            [sortFields]="['key', 'dataType', 'defaultValue']"
            [page]="page()"
            [pageSize]="pageSize()"
            [totalCount]="total()"
            (searchChange)="searchDraft = $event"
            (searchApply)="applySearch()"
            (sortByChange)="changeSort($event)"
            (sortDirToggle)="toggleSortDir()"
            (pageSizeChange)="changePageSize($event)"
            (pageChange)="changePage($event)"
          />
        </div>
      </section>
    </div>
  `,
})
export class PlatformConfigurationComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly configurationProxy = inject(ConfigurationService);
  private readonly themeService = inject(ThemeService);
  private readonly platformAdmin = inject(PlatformAdminService);
  private readonly pagedApi = inject(PagedApiService);
  readonly page = signal(1);
  readonly pageSize = signal(20);
  readonly total = signal(0);
  searchDraft = '';
  search = '';
  sortBy = '';
  sortDir = 'asc';
  readonly themes = ERP_THEMES;
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly rows = signal<any[]>([]);
  readonly selectedTheme = signal(this.themeService.current);
  readonly mfaCodes = signal<any[]>([]);
  newMfaCode = '';
  newMfaLabel = '';
  private readonly friendlyLabels: Record<string, [string, string]> = {
    'Security:MinimumPasswordLength': [
      'Minimum password length',
      'Minimum allowed password length enforced for all users.',
    ],
    'Localization:DefaultLanguage': [
      'Default language',
      'Default UI/email language when no user or tenant preference exists.',
    ],
    'Pagination:DefaultPageSize': [
      'Default page size',
      'Default number of rows per page in paged admin tables.',
    ],
    'Communication:EmailQueue:DispatchIntervalSeconds': [
      'Email dispatch interval (seconds)',
      'How often the background email worker processes the outbound queue.',
    ],
    'Platform:Jurisdiction:DefaultCountry': [
      'Default country',
      'Default ISO country code for new tenants (Bangladesh).',
    ],
    'Platform:Jurisdiction:DefaultCurrency': [
      'Default currency',
      'Default currency code for new tenants (BDT).',
    ],
    'Platform:Jurisdiction:DefaultTimeZone': [
      'Default time zone',
      'Default display time zone for new tenants (Asia/Dhaka).',
    ],
    'Platform:Localization:DefaultLanguage': [
      'Platform default language',
      'Default platform localization language.',
    ],
    'Platform:Localization:FallbackLanguage': [
      'Fallback language',
      'Language used when a resource translation is missing.',
    ],
    'Platform:Localization:SupportedLanguages': [
      'Supported languages',
      'Comma-separated language codes enabled on the platform.',
    ],
    'UI:Theme': [
      'UI theme',
      'Color palette used by the web console (warm, indigo, ocean, crimson, mustard, teal).',
    ],
    'Auth:RememberMeDays': [
      'Remember-me session days',
      'Number of days a user stays logged in when ?Keep me logged in? is selected.',
    ],
  };

  async ngOnInit(): Promise<void> {
    await this.load();
    await this.themeService.loadRemote();
    this.selectedTheme.set(this.themeService.current);
    await this.loadMfaCodes();
  }

  friendlyName(row: any): string {
    return this.friendlyLabels[row?.key]?.[0] ?? row?.displayNameKey ?? row?.key ?? '';
  }

  friendlyDescription(row: any): string {
    return this.friendlyLabels[row?.key]?.[1] ?? row?.descriptionKey ?? '';
  }

  async loadMfaCodes(): Promise<void> {
    try {
      const result: any = await firstValueFrom(this.platformAdmin.getMfaCodes());
      this.mfaCodes.set(Array.isArray(result) ? result : []);
    } catch {
      this.mfaCodes.set([]);
    }
  }

  async addMfaCode(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.platformAdmin.postMfaCode({
          code: this.newMfaCode,
          label: this.newMfaLabel || 'Platform admin code',
        }),
      );
      this.message.set('MFA code added');
      this.newMfaCode = '';
      this.newMfaLabel = '';
      await this.loadMfaCodes();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async removeMfaCode(code: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.platformAdmin.deleteMfaCode(code.id));
      this.message.set('MFA code removed');
      await this.loadMfaCodes();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  applySearch(): void {
    this.search = this.searchDraft.trim();
    this.page.set(1);
    void this.load();
  }
  changeSort(field: string): void {
    this.sortBy = field;
    this.page.set(1);
    void this.load();
  }
  toggleSortDir(): void {
    this.sortDir = this.sortDir === 'asc' ? 'desc' : 'asc';
    this.page.set(1);
    void this.load();
  }
  changePageSize(size: number): void {
    this.pageSize.set(Number(size) || 20);
    this.page.set(1);
    void this.load();
  }
  changePage(page: number): void {
    this.page.set(page);
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const params: any = { page: this.page(), pageSize: this.pageSize() };
      if (this.search) params.search = this.search;
      if (this.sortBy) {
        params.sortBy = this.sortBy;
        params.sortDir = this.sortDir;
      }
      const result: any = await firstValueFrom(
        this.pagedApi.get('/api/app/config/platform-values', params),
      );
      const items = Array.isArray(result) ? result : (result?.items ?? []);
      this.total.set(Number(result?.totalCount ?? items.length));
      const list = items.map((r: any) => ({
        ...r,
        originalValue: r.value ?? r.defaultValue ?? '',
        value: r.value ?? r.defaultValue ?? '',
      }));
      this.rows.set(list);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  isModified(row: any): boolean {
    return String(row.value ?? '') !== String(row.originalValue ?? '');
  }

  hasChanges(): boolean {
    return this.rows().some((r) => this.isModified(r));
  }

  async saveRow(row: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.configurationProxy.putConfigValues({
          key: row.key,
          scope: 'Platform',
          scopeReference: '',
          value: String(row.value ?? ''),
        }),
      );
      row.originalValue = row.value;
      this.rows.update((items) => [...items]);
      this.message.set(`${row.key} saved`);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async saveAll(): Promise<void> {
    this.error.set('');
    this.message.set('');
    const changed = this.rows().filter((r) => this.isModified(r));
    if (!changed.length) return;
    try {
      for (const row of changed) {
        await firstValueFrom(
          this.configurationProxy.putConfigValues({
            key: row.key,
            scope: 'Platform',
            scopeReference: '',
            value: String(row.value ?? ''),
          }),
        );
        row.originalValue = row.value;
      }
      this.rows.update((items) => [...items]);
      this.message.set(`${changed.length} configuration value(s) saved`);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async selectTheme(theme: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.configurationProxy.putPlatformUiTheme({ theme }));
      this.themeService.apply(theme);
      this.selectedTheme.set(theme);
      this.message.set(`Theme set to ${theme}`);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
