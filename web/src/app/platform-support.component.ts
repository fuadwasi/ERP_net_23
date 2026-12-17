import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { SupportAccessService } from './proxy/api/support-access.service';

@Component({
  selector: 'app-platform-support',
  imports: [FormsModule],
  template: `
    <div class="page-content">
      <header class="section-head">
        <h1>{{ i18n.t('nav.platformSupport') }}</h1>
      </header>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @if (message()) { <p class="success" role="status">{{ message() }}</p> }
      <section class="card">
        <form (ngSubmit)="requestSupportGrant()">
          <div class="form-grid">
            <label>Tenant ID<input name="grantTenantId" [(ngModel)]="grantTenantId" /></label>
            <label>Support engineer user ID<input name="grantEngineerId" [(ngModel)]="grantEngineerId" /></label>
            <label>Purpose<input name="grantPurpose" [(ngModel)]="grantPurpose" /></label>
            <label>Scope permissions (csv)<input name="grantScopes" [(ngModel)]="grantScopes" /></label>
          </div>
          <button type="submit">Request support grant</button>
        </form>
      </section>
    </div>
  `,
})
export class PlatformSupportComponent {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
  private readonly supportAccessProxy = inject(SupportAccessService);
  readonly error = signal('');
  readonly message = signal('');
  grantTenantId = '';
  grantEngineerId = '';
  grantPurpose = '';
  grantScopes = 'users.read';

  async requestSupportGrant(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.supportAccessProxy.postPlatformSupportAccessGrants({
          tenantId: this.grantTenantId,
          supportEngineerUserId: this.grantEngineerId || this.api.user()?.id,
          purpose: this.grantPurpose,
          scopePermissions: this.grantScopes.split(',').map((x) => x.trim()).filter(Boolean),
        }),
      );
      this.message.set('Support access grant requested');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
