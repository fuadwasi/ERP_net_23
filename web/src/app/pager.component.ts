import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { I18nService } from './i18n.service';

@Component({
  selector: 'app-pager',
  template: `
    @if (totalCount > 0) {
      <div class="pager" role="navigation" [attr.aria-label]="i18n.t('common.page')">
        <span class="muted">
          {{ i18n.t('common.page') }} {{ page }} {{ i18n.t('common.of') }} {{ totalPages }}
          ({{ i18n.t('common.total') }}: {{ totalCount }})
        </span>
        <div class="pager-actions">
          <button
            type="button"
            class="secondary"
            (click)="go(page - 1)"
            [disabled]="page <= 1"
          >
            {{ i18n.t('common.previous') }}
          </button>
          <button
            type="button"
            class="secondary"
            (click)="go(page + 1)"
            [disabled]="page >= totalPages"
          >
            {{ i18n.t('common.next') }}
          </button>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .pager {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 0.75rem;
        flex-wrap: wrap;
        margin-top: 0.75rem;
      }
      .pager-actions {
        display: flex;
        gap: 0.4rem;
      }
      .pager button {
        padding: 0.4rem 0.65rem;
        font-size: 0.82rem;
      }
    `,
  ],
})
export class PagerComponent {
  readonly i18n = inject(I18nService);
  @Input() page = 1;
  @Input() pageSize = 20;
  @Input() totalCount = 0;
  @Output() pageChange = new EventEmitter<number>();

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / Math.max(1, this.pageSize)));
  }

  go(target: number): void {
    if (target < 1 || target > this.totalPages || target === this.page) return;
    this.pageChange.emit(target);
  }
}
