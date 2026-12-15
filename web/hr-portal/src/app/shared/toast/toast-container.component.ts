import { Component, inject } from '@angular/core';
import { ToastService } from './toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  template: `
    <div class="fixed bottom-4 right-4 z-50 flex flex-col gap-2 max-w-sm" aria-live="polite">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          class="flex items-center justify-between gap-3 px-4 py-3 rounded-[4px] border text-[13px] font-medium shadow-md"
          [style.background-color]="toast.kind === 'error' ? '#FEF2F2' : toast.kind === 'success' ? '#ECFDF5' : '#FFFFFF'"
          [style.border-color]="toast.kind === 'error' ? 'var(--danger)' : toast.kind === 'success' ? 'var(--success)' : 'var(--line-strong)'"
          [style.color]="toast.kind === 'error' ? 'var(--danger)' : toast.kind === 'success' ? 'var(--success)' : 'var(--ink)'"
        >
          <span>{{ toast.text }}</span>
          <button
            type="button"
            class="bg-transparent border-0 font-bold cursor-pointer text-current"
            aria-label="Dismiss notification"
            (click)="toastService.dismiss(toast.id)"
          >
            ×
          </button>
        </div>
      }
    </div>
  `,
})
export class ToastContainerComponent {
  readonly toastService = inject(ToastService);
}
