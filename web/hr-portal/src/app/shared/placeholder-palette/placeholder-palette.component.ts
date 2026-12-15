import { CommonModule } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { PlaceholderInfo } from '../../features/emails/email-api.service';

@Component({
  selector: 'app-placeholder-palette',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="border border-[var(--line)] rounded-[4px] p-3 bg-[var(--head)]">
      <div class="text-[12px] font-bold uppercase tracking-wider text-[var(--muted)] mb-2">
        Allowed Placeholders (Click to Insert)
      </div>
      <div class="flex flex-wrap gap-1.5">
        @for (p of placeholders(); track p.token) {
          <button
            type="button"
            class="px-2 py-1 text-[12px] font-mono bg-white border border-[var(--line)] rounded-[4px] hover:border-[var(--brand)] cursor-pointer text-[var(--navy)]"
            [title]="p.filledFrom + ' — e.g. ' + p.example"
            (click)="selectToken.emit('{{' + p.token + '}}')"
          >
            {{ '{{' + p.token + '}}' }}
          </button>
        }
      </div>
    </div>
  `,
})
export class PlaceholderPaletteComponent {
  readonly placeholders = input.required<PlaceholderInfo[]>();
  readonly selectToken = output<string>();
}
