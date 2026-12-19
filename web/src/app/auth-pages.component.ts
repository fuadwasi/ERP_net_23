import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';
import { UsersService } from './proxy/api/users.service';

@Component({
  selector: 'app-recovery',
  imports: [FormsModule, RouterLink],
  template: `
    <main class="login-shell">
      <section class="card login-card">
        <div class="topline">
          <h1>{{ i18n.t('auth.forgot') }}</h1>
          <button type="button" class="link-button" (click)="i18n.toggle()">
            {{ i18n.t('common.languageSwitch') }}
          </button>
        </div>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        @if (message()) {
          <p class="success" role="status">{{ message() }}</p>
        }
        <form (ngSubmit)="requestRecovery()">
          <label for="recoveryEmail">{{ i18n.t('common.email') }}</label>
          <input
            id="recoveryEmail"
            name="recoveryEmail"
            type="email"
            [(ngModel)]="email"
            required
          />
          <button type="submit">Request recovery</button>
        </form>
        <hr />
        <form (ngSubmit)="confirmRecovery()">
          <label for="recoveryToken">Recovery token</label>
          <input id="recoveryToken" name="recoveryToken" [(ngModel)]="token" required />
          <label for="newPassword">New password</label>
          <input
            id="newPassword"
            name="newPassword"
            type="password"
            [(ngModel)]="newPassword"
            required
          />
          <button type="submit">Reset password</button>
        </form>
        <p>
          <a routerLink="/login">← {{ i18n.t('auth.signIn') }}</a>
        </p>
      </section>
    </main>
  `,
})
export class RecoveryComponent {
  readonly i18n = inject(I18nService);
  private readonly authProxy = inject(AbpAuthService);
  readonly error = signal('');
  readonly message = signal('');
  email = '';
  token = '';
  newPassword = '';

  async requestRecovery(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const r = await firstValueFrom(this.authProxy.postAuthRecoveryRequest({ email: this.email }));
      this.message.set(r?.message ?? 'Recovery queued');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async confirmRecovery(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.authProxy.postAuthRecoveryConfirm({
          token: this.token,
          newPassword: this.newPassword,
        }),
      );
      this.message.set('Password reset successfully');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}

@Component({
  selector: 'app-invitation-accept',
  imports: [FormsModule, RouterLink],
  template: `
    <main class="login-shell">
      <section class="card login-card">
        <div class="topline">
          <h1>{{ i18n.t('auth.inviteAccept') }}</h1>
          <button type="button" class="link-button" (click)="i18n.toggle()">
            {{ i18n.t('common.languageSwitch') }}
          </button>
        </div>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        @if (message()) {
          <p class="success" role="status">{{ message() }}</p>
        }
        <form (ngSubmit)="accept()">
          <label for="inviteToken">Invitation token</label>
          <input id="inviteToken" name="inviteToken" [(ngModel)]="token" required />
          <label for="inviteName">Display name</label>
          <input id="inviteName" name="inviteName" [(ngModel)]="displayName" />
          <label for="invitePhone">Phone number</label>
          <input
            id="invitePhone"
            name="invitePhone"
            type="tel"
            [(ngModel)]="phoneNumber"
            required
          />
          <label for="invitePassword">{{ i18n.t('common.password') }}</label>
          <input
            id="invitePassword"
            name="invitePassword"
            type="password"
            [(ngModel)]="password"
            required
          />
          <label for="inviteLocale">Locale</label>
          <select id="inviteLocale" name="inviteLocale" [(ngModel)]="preferredLanguage">
            <option value="en">en</option>
            <option value="bn-BD">bn-BD</option>
          </select>
          <button type="submit">Accept invitation</button>
        </form>
        <p>
          <a routerLink="/login">← {{ i18n.t('auth.signIn') }}</a>
        </p>
      </section>
    </main>
  `,
})
export class InvitationAcceptComponent {
  readonly i18n = inject(I18nService);
  private readonly usersProxy = inject(UsersService);
  private readonly router = inject(Router);
  readonly error = signal('');
  readonly message = signal('');
  token = '';
  displayName = '';
  password = '';
  phoneNumber = '';
  preferredLanguage = 'en';

  async accept(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.usersProxy.postInvitationsAccept({
          token: this.token,
          displayName: this.displayName,
          password: this.password,
          phoneNumber: this.phoneNumber,
          preferredLanguage: this.preferredLanguage,
        }),
      );
      this.message.set('Invitation accepted. Please sign in.');
      await this.router.navigateByUrl('/login');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
