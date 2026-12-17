import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { ConfigurationService } from './proxy/api/configuration.service';
import { ERP_THEMES, ThemeService } from './theme.service';

@Component({
  selector: 'app-platform-configuration',
  imports: [FormsModule],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformConfig') }}</h1>
        <div class="actions">
          <button type="button" (click)="saveAll()" [disabled]="!hasChanges()">Save all changes</button>
          <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
        </div>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="success" role="status">{{ message() }}</p> }
      @if (loading()) { <p class="muted">{{ i18n.t('common.loading') }}</p> }

      <section class="card">
        <h2>UI theme</h2>
        <p class="muted">Choose the color palette for the console. The selection is stored in platform configuration and applied to all users; local changes are cached in the browser.</p>
        <div class="theme-swatches">
          @for (theme of themes; track theme.id) {
            <button type="button" class="theme-swatch" [class.selected]="selectedTheme() === theme.id" (click)="selectTheme(theme.id)">
              <span class="theme-dots">
                @for (color of theme.swatches; track color) { <i [style.background]="color"></i> }
              </span>
              <span>{{ theme.label }}</span>
            </button>
          }
        </div>
        <p class="form-hint">Current theme: {{ selectedTheme() }}</p>
      </section>

      <section class="card">
        <h2>Platform configuration values</h2>
        <p class="muted">Edit a value and save that row, or change several rows and use “Save all changes”. Modified rows are highlighted.</p>
        <div class="table-wrap">
          <table>
            <thead><tr><th>Key</th><th>Type</th><th>Default</th><th>Platform value</th><th>Source / version</th><th>{{ i18n.t('common.actions') }}</th></tr></thead>
            <tbody>
              @for (row of rows(); track row.key) {
                <tr [class.modified-row]="isModified(row)">
                  <td>
                    <strong>{{ row.key }}</strong>
                    <div class="tenant-cell-sub">{{ row.descriptionKey || row.displayNameKey }}</div>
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
                    <button type="button" class="secondary" [disabled]="!isModified(row)" (click)="saveRow(row)">Save</button>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td></tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    </div>
  `,
})
export class PlatformConfigurationComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly configurationProxy = inject(ConfigurationService);
  private readonly themeService = inject(ThemeService);
  readonly themes = ERP_THEMES;
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly rows = signal<any[]>([]);
  readonly selectedTheme = signal(this.themeService.current);

  async ngOnInit(): Promise<void> {
    await this.load();
    await this.themeService.loadRemote();
    this.selectedTheme.set(this.themeService.current);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result: any = await firstValueFrom(this.configurationProxy.getConfigPlatformValues());
      const list = (Array.isArray(result) ? result : []).map((r: any) => ({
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
