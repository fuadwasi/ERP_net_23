import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { inject } from '@angular/core';

@Component({
  selector: 'app-table-bar',
  imports: [FormsModule, PagerComponent],
  template: `
    <div class="table-toolbar">
      <input
        type="search"
        [attr.name]="'search-' + tableKey"
        [ngModel]="search"
        (ngModelChange)="searchChange.emit($event)"
        (keyup.enter)="searchApply.emit()"
        [placeholder]="'Search ' + (label || tableKey)"
        [attr.aria-label]="'Search ' + (label || tableKey)"
      />
      <button type="button" class="secondary" (click)="searchApply.emit()">
        {{ i18n.t('common.search') }}
      </button>
      @if (sortFields.length) {
        <select
          [attr.name]="'sort-' + tableKey"
          [ngModel]="sortBy"
          (ngModelChange)="sortByChange.emit($event)"
          aria-label="Sort field"
        >
          <option value="">Sort: default</option>
          @for (f of sortFields; track f) {
            <option [value]="f">{{ f }}</option>
          }
        </select>
        <button
          type="button"
          class="secondary"
          (click)="sortDirToggle.emit()"
          aria-label="Toggle sort direction"
        >
          {{ sortDir === 'asc' ? 'ASC' : 'DESC' }}
        </button>
      }
      <select
        [attr.name]="'size-' + tableKey"
        [ngModel]="pageSize"
        (ngModelChange)="pageSizeChange.emit($event)"
        aria-label="Rows per page"
      >
        <option [ngValue]="10">10 / page</option>
        <option [ngValue]="20">20 / page</option>
        <option [ngValue]="50">50 / page</option>
      </select>
    </div>
    <app-pager
      [page]="page"
      [pageSize]="pageSize"
      [totalCount]="totalCount"
      (pageChange)="pageChange.emit($event)"
    />
  `,
  styles: [
    `
      .table-toolbar {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
        align-items: center;
        margin: 0.5rem 0;
      }
      .table-toolbar input[type='search'] {
        min-width: 220px;
      }
      .table-toolbar select,
      .table-toolbar button {
        font-size: 0.82rem;
      }
    `,
  ],
})
export class TableBarComponent {
  readonly i18n = inject(I18nService);
  @Input() tableKey = '';
  @Input() label = '';
  @Input() search = '';
  @Input() sortBy = '';
  @Input() sortDir = 'asc';
  @Input() sortFields: string[] = [];
  @Input() page = 1;
  @Input() pageSize = 20;
  @Input() totalCount = 0;
  @Output() searchChange = new EventEmitter<string>();
  @Output() searchApply = new EventEmitter<void>();
  @Output() sortByChange = new EventEmitter<string>();
  @Output() sortDirToggle = new EventEmitter<void>();
  @Output() pageSizeChange = new EventEmitter<number>();
  @Output() pageChange = new EventEmitter<number>();
}
