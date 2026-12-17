import { Component, OnInit, inject } from '@angular/core';
import { ApplicationLayoutComponent } from '@abp/ng.theme.basic';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-admin-layout',
  imports: [ApplicationLayoutComponent],
  template: `<abp-layout-application />`,
})
export class AdminLayoutComponent implements OnInit {
  private readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);

  ngOnInit(): void {
    this.i18n.applyUserPreference(this.api.user()?.preferredLanguage);
    void this.i18n.loadRemoteResources();
  }
}
