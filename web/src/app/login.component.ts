import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <main class="login-shell">
      <section class="card login-card">
        <div class="topline">
          <h1>{{ i18n.t('app.title') }}</h1>
          <button type="button" class="link-button" (click)="i18n.toggle()">
            {{ i18n.t('common.languageSwitch') }}
          </button>
        </div>
        <p class="muted">{{ i18n.t('app.subtitle') }}</p>
        <form (ngSubmit)="submit()">
          <label for="email">{{ i18n.t('auth.identifier') }}</label>
          <input
            id="email"
            name="email"
            type="text"
            [(ngModel)]="email"
            autocomplete="username"
            required
          />
          <label for="password">{{ i18n.t('auth.password') }}</label>
          <input
            id="password"
            name="password"
            type="password"
            [(ngModel)]="password"
            autocomplete="current-password"
            required
          />
          <label for="mfaCode">{{ i18n.t('auth.mfaCode') }}</label>
          <input
            id="mfaCode"
            name="mfaCode"
            type="text"
            inputmode="numeric"
            [(ngModel)]="mfaCode"
            autocomplete="one-time-code"
          />
          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }
          <button type="submit" [disabled]="loading()">{{ i18n.t('auth.signIn') }}</button>
        </form>
        <p class="auth-links">
          <a routerLink="/recovery">{{ i18n.t('auth.forgot') }}</a>
          ·
          <a routerLink="/invitations/accept">{{ i18n.t('auth.inviteAccept') }}</a>
        </p>
      </section>
    </main>
  `,
})
export class LoginComponent {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  email = '';
  password = '';
  mfaCode = '';
  readonly loading = signal(false);
  readonly error = signal('');

  async submit(): Promise<void> {
    if (!this.email || !this.password) return;
    this.loading.set(true);
    this.error.set('');
    try {
      if (this.mfaCode) {
        await this.api.loginAndSelectFirstTenant(this.email, this.password, this.mfaCode);
      } else {
        await this.api.loginAndSelectFirstTenant(this.email, this.password);
      }
      this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
      await this.i18n.loadRemoteResources();
      await this.router.navigateByUrl('/dashboard');
    } catch (error) {
      const raw = error instanceof Error ? error.message : '';
      const localized = raw.replace(/^[A-Z_]+:\s*/, '');
      this.error.set(localized && localized !== raw ? localized : this.i18n.t('auth.invalid'));
    } finally {
      this.loading.set(false);
    }
  }
}
