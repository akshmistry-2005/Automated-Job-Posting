import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import {
  Component,
  ContentChild,
  Input,
  OnDestroy,
  Output,
  EventEmitter,
  TemplateRef,
  computed,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

export type FilterOperator = 'contains' | 'equals' | 'startsWith';

export interface DataTableColumn<T> {
  key: keyof T & string;
  label: string;
  sortable?: boolean;
  filterable?: boolean;
  groupable?: boolean;
  isCode?: boolean;
  width?: string;
  formatter?: (row: T) => string;
}

interface ColumnFilterState {
  operator: FilterOperator;
  value: string;
}

export interface TableGroup<T> {
  groupValue: string;
  rows: T[];
}

@Component({
  selector: 'app-data-table',
  standalone: true,
  imports: [CommonModule, FormsModule, DragDropModule],
  styles: [
    `
      .dt-wrapper {
        background: #ffffff;
        border: 1px solid var(--line);
        border-radius: var(--radius-table);
      }

      .dt-toolbar {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        padding: 12px 16px;
        background: var(--head);
        border-bottom: 1px solid var(--line);
        flex-wrap: wrap;
      }

      .dt-group-panel {
        flex: 1 1 280px;
        min-height: 44px;
        height: 44px;
        display: flex;
        align-items: center;
        gap: 8px;
        padding: 0 12px;
        background: var(--head);
        border: 1px dashed var(--line-strong);
        border-radius: var(--radius-table);
        color: var(--muted);
        font-style: italic;
        font-size: 13px;
      }

      .dt-toolbar-actions {
        display: flex;
        align-items: center;
        gap: 8px;
        position: relative;
      }

      .dt-search-box {
        position: relative;
        width: 280px;
        height: 40px;
      }

      .dt-search-icon {
        position: absolute;
        left: 10px;
        top: 50%;
        transform: translateY(-50%);
        color: var(--muted);
        pointer-events: none;
      }

      .dt-search-input {
        width: 100%;
        height: 40px;
        padding: 0 12px 0 34px;
        border: 1px solid var(--line-strong);
        border-radius: var(--radius-table);
        background: #ffffff;
        font-size: 14px;
        color: var(--ink);
      }

      .dt-scroll {
        width: 100%;
        overflow-x: auto;
      }

      table.dt-table {
        width: 100%;
        border-collapse: collapse;
        table-layout: fixed;
      }

      .dt-header-row th {
        position: sticky;
        top: 0;
        z-index: 2;
        height: 44px;
        background: #ffffff;
        border-bottom: 1px solid var(--line-strong);
        border-right: 1px solid var(--row-sep);
        padding: 0 12px;
        text-align: left;
        font-size: 12px;
        font-weight: 700;
        letter-spacing: 0.04em;
        text-transform: uppercase;
        color: var(--ink);
        white-space: nowrap;
      }

      .dt-header-row th:last-child,
      .dt-filter-row th:last-child,
      .dt-body-row td:last-child {
        border-right: none;
      }

      .dt-th-inner {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 6px;
        position: relative;
      }

      .dt-sort-btn {
        display: inline-flex;
        align-items: center;
        gap: 4px;
        background: transparent;
        border: none;
        padding: 0;
        font: inherit;
        color: inherit;
        text-transform: inherit;
        letter-spacing: inherit;
        cursor: pointer;
        overflow: hidden;
        text-overflow: ellipsis;
      }

      .dt-funnel-btn {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 24px;
        height: 24px;
        border: none;
        background: transparent;
        color: var(--brand);
        cursor: pointer;
        flex-shrink: 0;
      }

      .dt-filter-menu {
        position: absolute;
        top: 38px;
        right: 0;
        z-index: 20;
        width: 220px;
        padding: 10px;
        background: #ffffff;
        border: 1px solid var(--line-strong);
        border-radius: var(--radius-table);
        box-shadow: 0 4px 12px rgba(16, 24, 40, 0.12);
        text-transform: none;
        letter-spacing: normal;
        font-weight: 400;
      }

      .dt-filter-row th {
        height: 44px;
        background: #ffffff;
        border-bottom: 1px solid var(--line);
        border-right: 1px solid var(--row-sep);
        padding: 0 10px;
      }

      .dt-col-filter {
        display: flex;
        align-items: center;
        gap: 6px;
        height: 36px;
        border-bottom: 1px solid transparent;
      }

      .dt-col-filter:focus-within {
        border-bottom: 1px solid var(--brand);
      }

      .dt-col-filter input {
        width: 100%;
        border: none;
        outline: none;
        background: transparent;
        font-size: 13px;
        color: var(--ink);
      }

      .dt-body-row {
        height: 48px;
        background: #ffffff;
      }

      .dt-body-row:hover {
        background: var(--row-hover);
      }

      .dt-body-row td {
        height: 48px;
        padding: 0 12px;
        border-bottom: 1px solid var(--row-sep);
        border-right: 1px solid var(--row-sep);
        font-size: 14px;
        color: var(--ink);
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
      }

      .dt-code-cell {
        font-weight: 700;
        color: var(--navy) !important;
      }

      .dt-group-row td {
        height: 44px;
        padding: 0 12px;
        background: var(--head);
        border-bottom: 1px solid var(--line);
        font-weight: 600;
        color: var(--ink);
      }

      .dt-footer {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        padding: 10px 16px;
        border-top: 1px solid var(--line-strong);
        background: #ffffff;
        font-size: 13px;
        color: var(--muted);
        flex-wrap: wrap;
      }

      .dt-page-btn {
        min-width: 32px;
        height: 32px;
        padding: 0 8px;
        border: 1px solid var(--line);
        background: #ffffff;
        color: var(--ink);
        border-radius: var(--radius-table);
        cursor: pointer;
      }

      .dt-page-btn.active {
        background: var(--brand);
        border-color: var(--brand);
        color: #ffffff;
        font-weight: 600;
      }

      .dt-page-btn:disabled {
        opacity: 0.45;
        cursor: not-allowed;
      }

      .dt-col-chooser {
        position: absolute;
        top: 44px;
        right: 0;
        z-index: 25;
        width: 220px;
        padding: 10px;
        background: #ffffff;
        border: 1px solid var(--line-strong);
        border-radius: var(--radius-table);
        box-shadow: 0 4px 12px rgba(16, 24, 40, 0.12);
      }
    `,
  ],
  template: `
    <div class="dt-wrapper">
      <!-- Toolbar: Group Panel + Export + Cols + Global Search -->
      <div class="dt-toolbar">
        <div
          class="dt-group-panel"
          cdkDropList
          id="dt-group-dropzone"
          [cdkDropListConnectedTo]="['dt-header-list']"
          (cdkDropListDropped)="onDropToGroup($event)"
        >
          @if (groupByKey(); as activeKey) {
            <span class="inline-flex items-center gap-2 px-2.5 py-1 bg-white border border-[var(--line-strong)] rounded-[2px] not-italic text-[12px] font-semibold text-[var(--ink)]">
              Grouped by: {{ getColumnLabel(activeKey) }}
              <button
                type="button"
                class="text-[var(--brand)] font-bold cursor-pointer bg-transparent border-0"
                aria-label="Clear grouping"
                (click)="setGroupBy(null)"
              >
                ×
              </button>
            </span>
          } @else {
            <span>Drag a column header here to group by that column</span>
          }
        </div>

        <div class="dt-toolbar-actions">
          <button type="button" class="btn btn-neutral" (click)="exportCsv()">
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
              <polyline points="7 10 12 15 17 10" />
              <line x1="12" y1="15" x2="12" y2="3" />
            </svg>
            Export
          </button>

          <button
            type="button"
            class="btn btn-neutral"
            aria-label="Column chooser"
            (click)="columnChooserOpen.set(!columnChooserOpen())"
          >
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <rect x="3" y="3" width="7" height="18" />
              <rect x="14" y="3" width="7" height="18" />
            </svg>
            Cols
          </button>

          @if (columnChooserOpen()) {
            <div class="dt-col-chooser" role="dialog" aria-label="Choose visible columns">
              <div class="text-[12px] font-bold uppercase tracking-wider mb-2 text-[var(--muted)]">Visible Columns</div>
              @for (col of columnsSignal(); track col.key) {
                <label class="flex items-center gap-2 py-1 text-[13px] cursor-pointer">
                  <input
                    type="checkbox"
                    [checked]="!hiddenColumns().has(col.key)"
                    (change)="toggleColumn(col.key)"
                  />
                  <span>{{ col.label }}</span>
                </label>
              }
            </div>
          }

          <div class="dt-search-box">
            <svg class="dt-search-icon" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <circle cx="11" cy="11" r="8" />
              <line x1="21" y1="21" x2="16.65" y2="16.65" />
            </svg>
            <input
              type="search"
              class="dt-search-input"
              placeholder="Search..."
              aria-label="Global table search"
              [ngModel]="searchInput()"
              (ngModelChange)="onSearchInput($event)"
            />
          </div>
        </div>
      </div>

      <!-- Table -->
      <div class="dt-scroll">
        <table class="dt-table">
          <thead>
            <tr
              class="dt-header-row"
              cdkDropList
              id="dt-header-list"
              cdkDropListOrientation="horizontal"
              [cdkDropListConnectedTo]="['dt-group-dropzone']"
              (cdkDropListDropped)="onReorderColumns($event)"
            >
              @for (col of visibleColumns(); track col.key) {
                <th
                  cdkDrag
                  [cdkDragData]="col.key"
                  [style.width]="col.width || null"
                  [attr.aria-sort]="getAriaSort(col.key)"
                >
                  <div class="dt-th-inner">
                    @if (col.sortable !== false) {
                      <button
                        type="button"
                        class="dt-sort-btn"
                        [attr.aria-label]="'Sort by ' + col.label"
                        (click)="toggleSort(col.key)"
                      >
                        <span>{{ col.label }}</span>
                        @if (sortKey() === col.key) {
                          <span aria-hidden="true">{{ sortDirection() === 'asc' ? '▲' : '▼' }}</span>
                        }
                      </button>
                    } @else {
                      <span>{{ col.label }}</span>
                    }

                    @if (col.filterable !== false) {
                      <button
                        type="button"
                        class="dt-funnel-btn"
                        [attr.aria-label]="'Open filter menu for ' + col.label"
                        (click)="toggleFilterMenu(col.key)"
                      >
                        <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                          <path d="M3 4h18l-7 8.5V19l-4 2v-8.5L3 4z" />
                        </svg>
                      </button>

                      @if (openFilterMenuKey() === col.key) {
                        <div class="dt-filter-menu">
                          <label class="block text-[12px] font-semibold mb-1">Operator</label>
                          <select
                            class="form-input !h-8 mb-2 text-[13px]"
                            [attr.aria-label]="'Filter operator for ' + col.label"
                            [ngModel]="getFilterState(col.key).operator"
                            (ngModelChange)="setFilterOperator(col.key, $event)"
                          >
                            <option value="contains">Contains</option>
                            <option value="equals">Equals</option>
                            <option value="startsWith">Starts with</option>
                          </select>
                          <label class="block text-[12px] font-semibold mb-1">Value</label>
                          <input
                            type="text"
                            class="form-input !h-8 text-[13px]"
                            [attr.aria-label]="'Filter value for ' + col.label"
                            [ngModel]="getFilterState(col.key).value"
                            (ngModelChange)="setFilterValue(col.key, $event)"
                          />
                          <div class="flex justify-end gap-2 mt-2">
                            <button
                              type="button"
                              class="text-[12px] text-[var(--muted)] bg-transparent border-0 cursor-pointer"
                              (click)="clearColumnFilter(col.key)"
                            >
                              Clear
                            </button>
                            <button
                              type="button"
                              class="text-[12px] font-semibold text-[var(--brand)] bg-transparent border-0 cursor-pointer"
                              (click)="openFilterMenuKey.set(null)"
                            >
                              Done
                            </button>
                          </div>
                        </div>
                      }
                    }
                  </div>
                </th>
              }
              @if (hasActions) {
                <th style="width: 110px">ACTIONS</th>
              }
            </tr>

            <!-- Filter Row -->
            <tr class="dt-filter-row">
              @for (col of visibleColumns(); track col.key) {
                <th>
                  @if (col.filterable !== false) {
                    <div class="dt-col-filter">
                      <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#6B7280" stroke-width="2" aria-hidden="true">
                        <circle cx="11" cy="11" r="8" />
                        <line x1="21" y1="21" x2="16.65" y2="16.65" />
                      </svg>
                      <input
                        type="text"
                        [attr.aria-label]="'Filter ' + col.label"
                        [ngModel]="getFilterState(col.key).value"
                        (ngModelChange)="setFilterValue(col.key, $event)"
                      />
                    </div>
                  }
                </th>
              }
              @if (hasActions) {
                <th></th>
              }
            </tr>
          </thead>

          <tbody>
            @if (loadingSignal()) {
              @for (s of [1, 2, 3, 4, 5]; track s) {
                <tr class="dt-body-row">
                  @for (col of visibleColumns(); track col.key) {
                    <td><div class="h-3.5 bg-[#E5E8EC] animate-pulse rounded-[2px]"></div></td>
                  }
                  @if (hasActions) {
                    <td><div class="h-3.5 bg-[#E5E8EC] animate-pulse rounded-[2px]"></div></td>
                  }
                </tr>
              }
            } @else if (errorSignal(); as err) {
              <tr class="dt-body-row">
                <td [attr.colspan]="colSpan()" class="text-center !py-8">
                  <div class="text-[var(--danger)] font-medium mb-2">{{ err }}</div>
                  <button type="button" class="btn btn-neutral" (click)="retry.emit()">Retry</button>
                </td>
              </tr>
            } @else if (processedRows().length === 0) {
              <tr class="dt-body-row">
                <td [attr.colspan]="colSpan()" class="text-center text-[var(--muted)] !py-8">
                  {{ emptyMessage }}
                </td>
              </tr>
            } @else if (groupByKey(); as gKey) {
              @for (grp of groupedRows(); track grp.groupValue) {
                <tr class="dt-group-row">
                  <td [attr.colspan]="colSpan()">
                    <button
                      type="button"
                      class="inline-flex items-center gap-2 bg-transparent border-0 font-semibold cursor-pointer"
                      (click)="toggleGroupExpand(grp.groupValue)"
                    >
                      <span>{{ collapsedGroups().has(grp.groupValue) ? '▸' : '▾' }}</span>
                      <span>{{ grp.groupValue }} ({{ grp.rows.length }})</span>
                    </button>
                  </td>
                </tr>
                @if (!collapsedGroups().has(grp.groupValue)) {
                  @for (row of grp.rows; track $index) {
                    <tr class="dt-body-row">
                      @for (col of visibleColumns(); track col.key) {
                        <td
                          [class.dt-code-cell]="col.isCode"
                          [title]="formatCell(row, col)"
                        >
                          {{ formatCell(row, col) }}
                        </td>
                      }
                      @if (hasActions && rowActionsTemplate) {
                        <td>
                          <ng-container *ngTemplateOutlet="rowActionsTemplate; context: { $implicit: row }" />
                        </td>
                      }
                    </tr>
                  }
                }
              }
            } @else {
              @for (row of pagedRows(); track $index) {
                <tr class="dt-body-row">
                  @for (col of visibleColumns(); track col.key) {
                    <td
                      [class.dt-code-cell]="col.isCode"
                      [title]="formatCell(row, col)"
                    >
                      {{ formatCell(row, col) }}
                    </td>
                  }
                  @if (hasActions && rowActionsTemplate) {
                    <td>
                      <ng-container *ngTemplateOutlet="rowActionsTemplate; context: { $implicit: row }" />
                    </td>
                  }
                </tr>
              }
            }
          </tbody>
        </table>
      </div>

      <!-- Footer -->
      <div class="dt-footer">
        <div>{{ showingSummary() }}</div>

        <div class="flex items-center gap-3">
          <label class="inline-flex items-center gap-1.5">
            <span>Rows:</span>
            <select
              class="h-8 px-2 border border-[var(--line)] rounded-[2px] bg-white text-[var(--ink)]"
              aria-label="Page size"
              [ngModel]="pageSizeSignal()"
              (ngModelChange)="setPageSize(+$event)"
            >
              @for (size of [10, 25, 50, 100]; track size) {
                <option [value]="size">{{ size }}</option>
              }
            </select>
          </label>

          <div class="flex items-center gap-1">
            <button
              type="button"
              class="dt-page-btn"
              aria-label="Previous page"
              [disabled]="currentPage() <= 1"
              (click)="goToPage(currentPage() - 1)"
            >
              &lt;
            </button>

            @for (p of pageNumbers(); track p) {
              <button
                type="button"
                class="dt-page-btn"
                [class.active]="p === currentPage()"
                (click)="goToPage(p)"
              >
                {{ p }}
              </button>
            }

            <button
              type="button"
              class="dt-page-btn"
              aria-label="Next page"
              [disabled]="currentPage() >= totalPages()"
              (click)="goToPage(currentPage() + 1)"
            >
              &gt;
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class DataTableComponent<T extends object> implements OnDestroy {
  @Input({ required: true }) set columns(value: DataTableColumn<T>[]) {
    this.columnsSignal.set(value);
  }
  @Input({ required: true }) set rows(value: T[]) {
    this.rowsSignal.set(value);
    this.currentPage.set(1);
  }
  @Input() set loading(value: boolean) {
    this.loadingSignal.set(value);
  }
  @Input() set error(value: string | null) {
    this.errorSignal.set(value);
  }
  @Input() emptyMessage = 'No records found.';
  @Input() exportFileName = 'export.csv';
  @Input() set pageSize(value: number) {
    this.pageSizeSignal.set(value);
  }

  @ContentChild('rowActions') rowActionsTemplate?: TemplateRef<{ $implicit: T }>;
  @Output() retry = new EventEmitter<void>();

  readonly columnsSignal = signal<DataTableColumn<T>[]>([]);
  readonly rowsSignal = signal<T[]>([]);
  readonly loadingSignal = signal(false);
  readonly errorSignal = signal<string | null>(null);
  readonly pageSizeSignal = signal(10);
  readonly currentPage = signal(1);

  readonly hiddenColumns = signal<Set<string>>(new Set());
  readonly columnChooserOpen = signal(false);
  readonly openFilterMenuKey = signal<string | null>(null);
  readonly searchInput = signal('');
  readonly globalSearch = signal('');
  readonly columnFilters = signal<Record<string, ColumnFilterState>>({});
  readonly sortKey = signal<string | null>(null);
  readonly sortDirection = signal<'asc' | 'desc' | null>(null);
  readonly groupByKey = signal<string | null>(null);
  readonly collapsedGroups = signal<Set<string>>(new Set());

  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  get hasActions(): boolean {
    return !!this.rowActionsTemplate;
  }

  readonly visibleColumns = computed(() => {
    const hidden = this.hiddenColumns();
    return this.columnsSignal().filter((c) => !hidden.has(c.key));
  });

  readonly colSpan = computed(() => this.visibleColumns().length + (this.hasActions ? 1 : 0));

  readonly processedRows = computed(() => {
    const rows = this.rowsSignal();
    const cols = this.columnsSignal();
    const visibleCols = this.visibleColumns();
    const filters = this.columnFilters();
    const globalQuery = this.globalSearch().trim().toLowerCase();

    let filtered = rows.filter((row) => {
      // Column filters combine with AND
      for (const col of cols) {
        const state = filters[col.key];
        if (!state || !state.value.trim()) {
          continue;
        }

        const cellValue = this.formatCell(row, col).toLowerCase();
        const needle = state.value.trim().toLowerCase();
        if (state.operator === 'equals' && cellValue !== needle) {
          return false;
        }
        if (state.operator === 'startsWith' && !cellValue.startsWith(needle)) {
          return false;
        }
        if (state.operator === 'contains' && !cellValue.includes(needle)) {
          return false;
        }
      }

      if (globalQuery) {
        const matched = visibleCols.some((col) =>
          this.formatCell(row, col).toLowerCase().includes(globalQuery),
        );
        if (!matched) {
          return false;
        }
      }

      return true;
    });

    const sKey = this.sortKey();
    const sDir = this.sortDirection();
    if (sKey && sDir) {
      const sortCol = cols.find((c) => c.key === sKey);
      if (sortCol) {
        filtered = [...filtered].sort((a, b) => {
          const av = this.formatCell(a, sortCol);
          const bv = this.formatCell(b, sortCol);
          const cmp = av.localeCompare(bv, undefined, { numeric: true, sensitivity: 'base' });
          return sDir === 'asc' ? cmp : -cmp;
        });
      }
    }

    return filtered;
  });

  readonly totalPages = computed(() => {
    const total = this.processedRows().length;
    const size = this.pageSizeSignal();
    return Math.max(1, Math.ceil(total / size));
  });

  readonly pageNumbers = computed(() => {
    const total = this.totalPages();
    return Array.from({ length: total }, (_, idx) => idx + 1);
  });

  readonly pagedRows = computed(() => {
    const page = Math.min(this.currentPage(), this.totalPages());
    const size = this.pageSizeSignal();
    const start = (page - 1) * size;
    return this.processedRows().slice(start, start + size);
  });

  readonly groupedRows = computed<TableGroup<T>[]>(() => {
    const key = this.groupByKey();
    if (!key) {
      return [];
    }
    const col = this.columnsSignal().find((c) => c.key === key);
    if (!col) {
      return [];
    }

    const groups = new Map<string, T[]>();
    for (const row of this.processedRows()) {
      const val = this.formatCell(row, col) || '(Empty)';
      const bucket = groups.get(val) ?? [];
      bucket.push(row);
      groups.set(val, bucket);
    }

    return Array.from(groups.entries()).map(([groupValue, rows]) => ({ groupValue, rows }));
  });

  readonly showingSummary = computed(() => {
    const total = this.processedRows().length;
    if (total === 0) {
      return 'Showing 0 of 0';
    }
    if (this.groupByKey()) {
      return `Showing 1 to ${total} of ${total}`;
    }
    const page = Math.min(this.currentPage(), this.totalPages());
    const size = this.pageSizeSignal();
    const start = (page - 1) * size + 1;
    const end = Math.min(page * size, total);
    return `Showing ${start} to ${end} of ${total}`;
  });

  ngOnDestroy(): void {
    if (this.searchTimer) {
      clearTimeout(this.searchTimer);
    }
  }

  onSearchInput(value: string): void {
    this.searchInput.set(value);
    if (this.searchTimer) {
      clearTimeout(this.searchTimer);
    }
    this.searchTimer = setTimeout(() => {
      this.globalSearch.set(value);
      this.currentPage.set(1);
    }, 300);
  }

  getFilterState(key: string): ColumnFilterState {
    return this.columnFilters()[key] ?? { operator: 'contains', value: '' };
  }

  setFilterOperator(key: string, operator: FilterOperator): void {
    const current = this.getFilterState(key);
    this.columnFilters.update((all) => ({ ...all, [key]: { ...current, operator } }));
    this.currentPage.set(1);
  }

  setFilterValue(key: string, value: string): void {
    const current = this.getFilterState(key);
    this.columnFilters.update((all) => ({ ...all, [key]: { ...current, value } }));
    this.currentPage.set(1);
  }

  clearColumnFilter(key: string): void {
    this.columnFilters.update((all) => {
      const copy = { ...all };
      delete copy[key];
      return copy;
    });
    this.openFilterMenuKey.set(null);
    this.currentPage.set(1);
  }

  toggleFilterMenu(key: string): void {
    this.openFilterMenuKey.set(this.openFilterMenuKey() === key ? null : key);
  }

  toggleSort(key: string): void {
    if (this.sortKey() !== key) {
      this.sortKey.set(key);
      this.sortDirection.set('asc');
    } else if (this.sortDirection() === 'asc') {
      this.sortDirection.set('desc');
    } else {
      this.sortKey.set(null);
      this.sortDirection.set(null);
    }
    this.currentPage.set(1);
  }

  getAriaSort(key: string): 'ascending' | 'descending' | 'none' {
    if (this.sortKey() !== key) {
      return 'none';
    }
    return this.sortDirection() === 'asc' ? 'ascending' : 'descending';
  }

  toggleColumn(key: string): void {
    this.hiddenColumns.update((set) => {
      const next = new Set(set);
      if (next.has(key)) {
        next.delete(key);
      } else {
        next.add(key);
      }
      return next;
    });
  }

  setGroupBy(key: string | null): void {
    this.groupByKey.set(key);
    this.collapsedGroups.set(new Set());
  }

  toggleGroupExpand(groupValue: string): void {
    this.collapsedGroups.update((set) => {
      const next = new Set(set);
      if (next.has(groupValue)) {
        next.delete(groupValue);
      } else {
        next.add(groupValue);
      }
      return next;
    });
  }

  onDropToGroup(event: CdkDragDrop<unknown>): void {
    const colKey = event.item.data as string | undefined;
    if (!colKey) {
      return;
    }
    const col = this.columnsSignal().find((c) => c.key === colKey);
    if (col && col.groupable !== false) {
      this.setGroupBy(col.key);
    }
  }

  onReorderColumns(event: CdkDragDrop<unknown>): void {
    if (event.previousContainer !== event.container) {
      return;
    }
    const cols = [...this.columnsSignal()];
    const [moved] = cols.splice(event.previousIndex, 1);
    if (moved) {
      cols.splice(event.currentIndex, 0, moved);
      this.columnsSignal.set(cols);
    }
  }

  getColumnLabel(key: string): string {
    return this.columnsSignal().find((c) => c.key === key)?.label ?? key;
  }

  formatCell(row: T, col: DataTableColumn<T>): string {
    if (col.formatter) {
      return col.formatter(row);
    }
    const raw = row[col.key];
    return raw === null || raw === undefined ? '' : String(raw);
  }

  setPageSize(size: number): void {
    this.pageSizeSignal.set(size);
    this.currentPage.set(1);
  }

  goToPage(page: number): void {
    this.currentPage.set(Math.min(Math.max(1, page), this.totalPages()));
  }

  buildCsv(): string {
    const cols = this.visibleColumns();
    const escape = (val: string): string => {
      if (val.includes(',') || val.includes('"') || val.includes('\n')) {
        return `"${val.replace(/"/g, '""')}"`;
      }
      return val;
    };

    const header = cols.map((c) => escape(c.label)).join(',');
    const lines = this.processedRows().map((row) =>
      cols.map((c) => escape(this.formatCell(row, c))).join(','),
    );
    return [header, ...lines].join('\n');
  }

  exportCsv(): void {
    const csv = this.buildCsv();
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = this.exportFileName;
    link.click();
    URL.revokeObjectURL(url);
  }
}
