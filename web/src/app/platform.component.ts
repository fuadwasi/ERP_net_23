import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from './i18n.service';
import { ApiService } from './api.service';

@Component({
  selector: 'app-platform',
  imports: [RouterLink],
  template: `
    <main class="content standalone">
      <h1>{{ i18n.t('nav.platform') }}</h1>
      <p class="muted">{{ i18n.t('dashboard.platformOnly') }}</p>
      <a routerLink="/dashboard">{{ i18n.t('nav.dashboard') }}</a>
    </main>
  `,
})
export class PlatformComponent {
  readonly i18n = inject(I18nService);
  readonly api = inject(ApiService);
}
