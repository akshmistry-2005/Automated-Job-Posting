import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { PlaceholderPaletteComponent } from '../../shared/placeholder-palette/placeholder-palette.component';
import { ToastService } from '../../shared/toast/toast.service';
import { EmailApiService, PlaceholderInfo } from '../emails/email-api.service';
import {
  EvaluationAndOnboardingApiService,
  EvaluationCandidate,
  EvaluationJobDetail,
} from './evaluation-onboarding-api.service';

@Component({
  selector: 'app-offer-letter',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, PlaceholderPaletteComponent],
  template: `
    <div class="flex flex-col gap-6">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Send Offer Letter &amp; Hire</h1>
        <a [routerLink]="['/evaluation', jobId()]" class="btn btn-neutral">Back to Evaluation</a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading offer composer...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        @if (jobDetail()?.vacancyWarning) {
          <div role="status" class="panel p-4 border-[var(--warning)] bg-amber-50 text-[13px] text-[var(--navy)]">
            <strong>Vacancy Warning:</strong> This job already has {{ jobDetail()?.hiredCount }} of {{ jobDetail()?.vacancies }} positions filled.
            Sending this offer will hire above target vacancies.
          </div>
        }

        @if (candidate(); as c) {
          <div class="panel p-4 text-[14px] flex flex-wrap gap-6 bg-[var(--head)]">
            <span><strong>Candidate:</strong> {{ c.fullName }} ({{ c.applicationCode }})</span>
            <span><strong>Email:</strong> {{ c.email }}</span>
            <span><strong>Role:</strong> {{ jobDetail()?.jobCode }} — {{ jobDetail()?.jobTitle }}</span>
          </div>
        }

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <form [formGroup]="form" (ngSubmit)="sendOffer()" class="panel p-6 flex flex-col gap-4" novalidate>
            @if (formError(); as err) {
              <div role="alert" class="p-3 rounded-[4px] border border-[var(--danger)] bg-red-50 text-[var(--danger)] text-[13px]">
                {{ err }}
              </div>
            }

            <div>
              <label for="offer-joining-date" class="block text-[13px] font-semibold mb-1">Joining Date</label>
              <input id="offer-joining-date" type="date" class="form-input" formControlName="joiningDate" />
            </div>

            <div>
              <label for="offer-subject" class="block text-[13px] font-semibold mb-1">Subject</label>
              <input
                id="offer-subject"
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
              <label for="offer-body" class="block text-[13px] font-semibold mb-1">Offer Letter Body HTML</label>
              <textarea
                id="offer-body"
                rows="9"
                class="form-input font-mono text-[13px]"
                formControlName="bodyHtml"
                (focus)="activeField.set('bodyHtml')"
              ></textarea>
            </div>

            <div class="flex justify-end gap-2">
              <button type="button" class="btn btn-neutral" [disabled]="previewing()" (click)="preview()">
                {{ previewing() ? 'Previewing...' : 'Preview Offer' }}
              </button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">
                {{ submitting() ? 'Hiring...' : 'Send Offer & Hire' }}
              </button>
            </div>
          </form>

          <div class="panel p-6 flex flex-col gap-3">
            <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Offer Email Preview</h2>
            @if (previewResult(); as p) {
              <div class="text-[13px] border border-[var(--line)] rounded-[4px] p-3 bg-[var(--head)]">
                <strong>Subject:</strong> {{ p.subject }}
              </div>
              <iframe
                title="Offer Letter Preview"
                class="w-full min-h-[360px] border border-[var(--line)] rounded-[4px] bg-white"
                sandbox=""
                [srcdoc]="safePreviewHtml()"
              ></iframe>
            } @else {
              <div class="text-[var(--muted)] text-[14px] py-12 text-center border border-dashed border-[var(--line)] rounded-[4px]">
                Click "Preview Offer" to inspect the filled Offer Letter before hiring.
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class OfferLetterComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly evalApi = inject(EvaluationAndOnboardingApiService);
  private readonly emailApi = inject(EmailApiService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly toast = inject(ToastService);

  readonly jobId = signal(0);
  readonly applicationId = signal(0);
  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly jobDetail = signal<EvaluationJobDetail | null>(null);
  readonly candidate = signal<EvaluationCandidate | null>(null);
  readonly placeholders = signal<PlaceholderInfo[]>([]);
  readonly activeField = signal<'subject' | 'bodyHtml'>('bodyHtml');
  readonly previewing = signal(false);
  readonly submitting = signal(false);
  readonly formError = signal<string | null>(null);
  readonly previewResult = signal<{ subject: string; bodyHtml: string } | null>(null);

  readonly safePreviewHtml = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(this.previewResult()?.bodyHtml ?? ''),
  );

  readonly form = this.fb.nonNullable.group({
    joiningDate: [this.defaultJoiningDate(), [Validators.required]],
    subject: ['Offer of employment: {{job_title}} at {{company_name}}', [Validators.required]],
    bodyHtml: [
      '<p>Dear {{candidate_name}},</p><p>We are pleased to offer you <strong>{{job_title}}</strong> ({{job_id}}) at {{company_name}} with a joining date of {{joining_date}}.</p>',
      [Validators.required],
    ],
  });

  ngOnInit(): void {
    this.jobId.set(Number(this.route.snapshot.paramMap.get('jobId')));
    this.applicationId.set(Number(this.route.snapshot.paramMap.get('applicationId')));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.evalApi.getJobEvaluation(this.jobId()).subscribe({
      next: (detail) => {
        this.jobDetail.set(detail);
        const found = detail.candidates.find((c) => c.applicationId === this.applicationId()) ?? null;
        this.candidate.set(found);

        this.emailApi.listTemplates().subscribe({
          next: (tpls) => {
            const offerTpl = tpls.find((t) => t.templateType === 'OfferLetter');
            if (offerTpl) {
              this.form.patchValue({ subject: offerTpl.subject, bodyHtml: offerTpl.bodyHtml });
            }
          },
        });

        this.emailApi.getPlaceholders().subscribe({
          next: (phs) => {
            this.placeholders.set(phs);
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

  insertToken(token: string): void {
    const field = this.activeField();
    const control = this.form.controls[field];
    const current = control.value ?? '';
    control.setValue(current + (current.length > 0 && !current.endsWith(' ') ? ' ' : '') + token);
  }

  preview(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.formError.set(null);
    this.previewing.set(true);
    this.evalApi.previewOffer(this.applicationId(), this.form.getRawValue()).subscribe({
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

  sendOffer(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formError.set('Joining date, subject, and body are required.');
      return;
    }

    this.formError.set(null);
    this.submitting.set(true);
    this.evalApi.hire(this.applicationId(), this.form.getRawValue()).subscribe({
      next: (res) => {
        this.submitting.set(false);
        this.toast.success('Candidate hired, offer queued, and onboarding case created.');
        void this.router.navigate(['/hr-verification', res.onboardingCaseId]);
      },
      error: (err) => {
        this.submitting.set(false);
        const msg = extractApiError(err).message;
        this.formError.set(msg);
        this.toast.error(msg);
      },
    });
  }

  private defaultJoiningDate(): string {
    const d = new Date();
    d.setDate(d.getDate() + 14);
    return d.toISOString().slice(0, 10);
  }
}
