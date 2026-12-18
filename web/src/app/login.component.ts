import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiError, ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { ThemeService } from './theme.service';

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

        @if (!mfaStep()) {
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
            <label
              class="check"
              style="display:flex;flex-direction:row;align-items:center;gap:.45rem;margin-bottom:.9rem"
            >
              <input
                id="rememberMe"
                name="rememberMe"
                type="checkbox"
                [(ngModel)]="rememberMe"
                style="width:auto;margin:0"
              />
              Keep me logged in
            </label>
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
        } @else {
          <h2>{{ i18n.t('auth.mfaTitle') }}</h2>
          <p class="muted">{{ i18n.t('auth.mfaPrompt') }}</p>
          <form (ngSubmit)="submitMfa()">
            <label for="mfaCode">{{ i18n.t('auth.mfaCodeInput') }}</label>
            <input
              id="mfaCode"
              name="mfaCode"
              type="text"
              inputmode="numeric"
              [(ngModel)]="mfaCode"
              autocomplete="one-time-code"
              required
            />
            @if (error()) {
              <p class="error" role="alert">{{ error() }}</p>
            }
            <div class="mfa-actions">
              <button type="submit" [disabled]="loading() || !mfaCode.trim()">
                {{ i18n.t('auth.verifyMfa') }}
              </button>
              <button
                type="button"
                class="secondary"
                (click)="backToCredentials()"
                [disabled]="loading()"
              >
                {{ i18n.t('auth.mfaBack') }}
              </button>
            </div>
          </form>
        }
      </section>
    </main>
  `,
})
export class LoginComponent {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly theme = inject(ThemeService);
  email = '';
  password = '';
  mfaCode = '';
  rememberMe = false;
  readonly loading = signal(false);
  readonly error = signal('');
  readonly mfaStep = signal(false);

  async submit(): Promise<void> {
    if (!this.email || !this.password || this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try {
      await (this.rememberMe
        ? this.api.loginAndSelectFirstTenant(this.email, this.password, undefined, true)
        : this.api.loginAndSelectFirstTenant(this.email, this.password));
      await this.finishLogin();
    } catch (error) {
      if (error instanceof ApiError && error.code === 'MFA_REQUIRED') {
        this.mfaCode = '';
        this.mfaStep.set(true);
      } else {
        this.error.set(this.errorMessage(error));
      }
    } finally {
      this.loading.set(false);
    }
  }

  async submitMfa(): Promise<void> {
    const code = this.mfaCode.trim();
    if (!code || this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try {
      await (this.rememberMe
        ? this.api.loginAndSelectFirstTenant(this.email, this.password, code, true)
        : this.api.loginAndSelectFirstTenant(this.email, this.password, code));
      await this.finishLogin();
    } catch (error) {
      if (
        error instanceof ApiError &&
        (error.code === 'UNAUTHENTICATED' || error.code === 'MFA_REQUIRED')
      ) {
        this.error.set(this.i18n.t('auth.mfaInvalid'));
      } else {
        this.error.set(this.errorMessage(error));
      }
    } finally {
      this.loading.set(false);
    }
  }

  backToCredentials(): void {
    this.mfaStep.set(false);
    this.mfaCode = '';
    this.error.set('');
  }

  private async finishLogin(): Promise<void> {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    await this.i18n.loadRemoteResources();
    await this.theme.loadRemote();
    let target =
      this.api.user()?.isPlatformAdmin && !this.api.tenantId() ? '/platform' : '/dashboard';
    if (!target.startsWith('/platform')) {
      try {
        const workspace: any = await this.api.getMyWorkspace();
        if (workspace && Array.isArray(workspace.permissions)) {
          const perms: string[] = workspace.permissions;
          const canAdmin =
            this.api.user()?.isPlatformAdmin ||
            perms.includes('users.manage') ||
            perms.includes('authorization.manage') ||
            perms.includes('platform.tenants.manage');
          if (!canAdmin) target = '/me';
        }
      } catch {
        /* default to dashboard */
      }
    }
    await this.router.navigateByUrl(target);
  }

  private errorMessage(error: unknown): string {
    if (error instanceof ApiError && error.code === 'NO_ACTIVE_TENANT') {
      return this.i18n.t('auth.noActiveTenant');
    }
    const raw = error instanceof Error ? error.message : '';
    const localized = raw.replace(/^[A-Z_]+:\s*/, '');
    return localized && localized !== raw ? localized : this.i18n.t('auth.invalid');
  }
}
