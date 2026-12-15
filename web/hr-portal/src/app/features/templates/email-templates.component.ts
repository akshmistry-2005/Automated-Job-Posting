import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { PlaceholderPaletteComponent } from '../../shared/placeholder-palette/placeholder-palette.component';
import { ToastService } from '../../shared/toast/toast.service';
import { EmailApiService, EmailTemplate, EmailTemplateType, PlaceholderInfo } from '../emails/email-api.service';

const TEMPLATE_LABELS: Record<EmailTemplateType, string> = {
  ApplicantConfirmation: 'Applicant Confirmation',
  Shortlist: 'Shortlist Notification',
  Interview: 'Interview Invite',
  OfferLetter: 'Offer Letter',
};

function resolveRouteTemplateType(raw: string | null): EmailTemplateType {
  switch ((raw ?? '').toLowerCase()) {
    case 'shortlist':
      return 'Shortlist';
    case 'interview':
      return 'Interview';
    case 'offer':
    case 'offerletter':
      return 'OfferLetter';
    default:
      return 'ApplicantConfirmation';
  }
}

@Component({
  selector: 'app-email-templates',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PlaceholderPaletteComponent],
  template: `
    <div class="flex flex-col gap-4">
      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading email templates...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <!-- Template type selector -->
        <div class="panel p-4 flex flex-wrap gap-2">
          @for (tpl of templates(); track tpl.templateType) {
            <button
              type="button"
              class="btn"
              [class.btn-primary]="selectedType() === tpl.templateType"
              [class.btn-neutral]="selectedType() !== tpl.templateType"
              (click)="selectTemplate(tpl.templateType)"
            >
              {{ labelFor(tpl.templateType) }}
            </button>
          }
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <form [formGroup]="form" (ngSubmit)="save()" class="panel p-6 flex flex-col gap-4" novalidate>
            <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">
              Edit {{ labelFor(selectedType()) }}
            </h2>

            @if (formError(); as err) {
              <div role="alert" class="p-3 rounded-[4px] border border-[var(--danger)] bg-red-50 text-[var(--danger)] text-[13px]">
                {{ err }}
              </div>
            }

            <div>
              <label for="tpl-name" class="block text-[13px] font-semibold mb-1">Template Name</label>
              <input id="tpl-name" type="text" class="form-input" formControlName="name" />
            </div>

            <div>
              <label for="tpl-subject" class="block text-[13px] font-semibold mb-1">Subject</label>
              <input
                id="tpl-subject"
                type="text"
                class="form-input"
                formControlName="subject"
                (focus)="activeField.set('subject')"
              />
            </div>

            <app-placeholder-palette
              [placeholders]="placeholders()"
              (selectToken)="insertToken($event)"
            />

            <div>
              <label for="tpl-body" class="block text-[13px] font-semibold mb-1">Body HTML</label>
              <textarea
                id="tpl-body"
                rows="10"
                class="form-input font-mono text-[13px]"
                formControlName="bodyHtml"
                (focus)="activeField.set('bodyHtml')"
              ></textarea>
            </div>

            <div class="flex justify-end gap-2">
              <button type="button" class="btn btn-neutral" [disabled]="previewing()" (click)="preview()">
                {{ previewing() ? 'Rendering...' : 'Preview with Sample Data' }}
              </button>
              <button type="submit" class="btn btn-primary" [disabled]="saving()">
                {{ saving() ? 'Saving...' : 'Save Template' }}
              </button>
            </div>
          </form>

          <div class="panel p-6 flex flex-col gap-3">
            <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Sample Preview</h2>
            @if (previewResult(); as p) {
              <div class="text-[13px] border border-[var(--line)] rounded-[4px] p-3 bg-[var(--head)]">
                <strong>Subject:</strong> {{ p.subject }}
              </div>
              <iframe
                title="Email Template Sample Preview"
                class="w-full min-h-[380px] border border-[var(--line)] rounded-[4px] bg-white"
                sandbox=""
                [srcdoc]="safePreviewHtml()"
              ></iframe>
            } @else {
              <div class="text-[var(--muted)] text-[14px] py-12 text-center border border-dashed border-[var(--line)] rounded-[4px]">
                Click "Preview with Sample Data" to inspect rendered subject and branded HTML layout.
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class EmailTemplatesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(EmailApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly templates = signal<EmailTemplate[]>([]);
  readonly placeholders = signal<PlaceholderInfo[]>([]);
  readonly selectedType = signal<EmailTemplateType>('ApplicantConfirmation');
  readonly activeField = signal<'subject' | 'bodyHtml'>('bodyHtml');
  readonly saving = signal(false);
  readonly previewing = signal(false);
  readonly formError = signal<string | null>(null);
  readonly previewResult = signal<{ subject: string; bodyHtml: string } | null>(null);

  readonly safePreviewHtml = computed<SafeHtml>(() => {
    const html = this.previewResult()?.bodyHtml ?? '';
    return this.sanitizer.bypassSecurityTrustHtml(html);
  });

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required]],
    subject: ['', [Validators.required]],
    bodyHtml: ['', [Validators.required]],
  });

  ngOnInit(): void {
    const typeParam = this.route.snapshot.paramMap.get('type');
    if (typeParam) {
      this.selectedType.set(resolveRouteTemplateType(typeParam));
    }

    this.route.paramMap.subscribe((params) => {
      const next = params.get('type');
      if (next && this.templates().length > 0) {
        this.selectTemplate(resolveRouteTemplateType(next));
      }
    });

    this.load();
  }

  labelFor(type: EmailTemplateType): string {
    return TEMPLATE_LABELS[type] ?? type;
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.api.listTemplates().subscribe({
      next: (list) => {
        this.templates.set(list);
        this.api.getPlaceholders().subscribe({
          next: (phs) => {
            this.placeholders.set(phs);
            this.applySelectedTemplate(this.selectedType(), list);
            this.loading.set(false);
          },
          error: (err) => {
            this.loadError.set(extractApiError(err).message);
            this.loading.set(false);
          },
        });
      },
      error: (err) => {
        this.loadError.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  selectTemplate(type: EmailTemplateType): void {
    this.selectedType.set(type);
    this.formError.set(null);
    this.previewResult.set(null);
    this.applySelectedTemplate(type, this.templates());
  }

  insertToken(token: string): void {
    const field = this.activeField();
    const control = this.form.controls[field];
    const current = control.value ?? '';
    control.setValue(current + (current.length > 0 && !current.endsWith(' ') ? ' ' : '') + token);
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formError.set('Name, Subject, and Body HTML are required.');
      return;
    }

    this.formError.set(null);
    this.saving.set(true);
    const type = this.selectedType();
    this.api.updateTemplate(type, this.form.getRawValue()).subscribe({
      next: (updated) => {
        this.templates.update((list) =>
          list.map((t) => (t.templateType === type ? updated : t)),
        );
        this.saving.set(false);
        this.toast.success(`${this.labelFor(type)} template saved.`);
      },
      error: (err) => {
        this.saving.set(false);
        const msg = extractApiError(err).message;
        this.formError.set(msg);
        this.toast.error(msg);
      },
    });
  }

  preview(): void {
    this.formError.set(null);
    this.previewing.set(true);
    this.api.previewTemplate(this.selectedType(), this.form.getRawValue()).subscribe({
      next: (res) => {
        this.previewResult.set(res);
        this.previewing.set(false);
      },
      error: (err) => {
        this.previewing.set(false);
        const msg = extractApiError(err).message;
        this.formError.set(msg);
        this.toast.error(msg);
      },
    });
  }

  private applySelectedTemplate(type: EmailTemplateType, list: EmailTemplate[]): void {
    const found = list.find((t) => t.templateType === type) ?? list[0];
    if (found) {
      this.selectedType.set(found.templateType);
      this.form.setValue({
        name: found.name,
        subject: found.subject,
        bodyHtml: found.bodyHtml,
      });
    }
  }
}
