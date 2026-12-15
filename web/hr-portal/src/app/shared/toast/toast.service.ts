import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  id: number;
  kind: 'success' | 'error' | 'info';
  text: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  private readonly _toasts = signal<ToastMessage[]>([]);
  readonly toasts = this._toasts.asReadonly();

  show(kind: ToastMessage['kind'], text: string, durationMs = 4000): void {
    const id = this.nextId++;
    this._toasts.update((items) => [...items, { id, kind, text }]);
    if (durationMs > 0) {
      setTimeout(() => this.dismiss(id), durationMs);
    }
  }

  success(text: string): void {
    this.show('success', text);
  }

  error(text: string): void {
    this.show('error', text, 6000);
  }

  dismiss(id: number): void {
    this._toasts.update((items) => items.filter((item) => item.id !== id));
  }
}
