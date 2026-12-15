import { A11yModule } from '@angular/cdk/a11y';
import { Component, EventEmitter, HostListener, Input, Output } from '@angular/core';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [A11yModule],
  template: `
    @if (open) {
      <div class="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" (click)="cancelled.emit()">
        <div
          cdkTrapFocus
          cdkTrapFocusAutoCapture
          role="dialog"
          aria-modal="true"
          [attr.aria-label]="title"
          class="w-full max-w-md bg-white border border-[var(--line)] rounded-[6px] p-6 shadow-lg"
          (click)="$event.stopPropagation()"
        >
          <h2 class="text-[18px] font-bold text-[var(--navy)] m-0 mb-2">{{ title }}</h2>
          <p class="text-[14px] text-[var(--ink)] m-0 mb-6">{{ message }}</p>
          <div class="flex justify-end gap-2">
            <button type="button" class="btn btn-neutral" (click)="cancelled.emit()">Cancel</button>
            <button
              type="button"
              class="btn"
              [class.btn-danger]="destructive"
              [class.btn-primary]="!destructive"
              (click)="confirmed.emit()"
            >
              {{ confirmLabel }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class ConfirmDialogComponent {
  @Input() open = false;
  @Input() title = 'Confirm action';
  @Input() message = 'Are you sure?';
  @Input() confirmLabel = 'Confirm';
  @Input() destructive = true;

  @Output() confirmed = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.open) {
      this.cancelled.emit();
    }
  }
}
