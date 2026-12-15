import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { PlaceholderPaletteComponent } from '../../shared/placeholder-palette/placeholder-palette.component';
import { ToastService } from '../../shared/toast/toast.service';
import { EmailApiService, PlaceholderInfo } from '../emails/email-api.service';
import { ApplicationRow, PostedJobsApiService } from '../posted-jobs/posted-jobs-api.service';
import { SetupApiService } from '../setup/setup-api.service';
import { GoogleConnectionStatus, InterviewMode, InterviewsApiService } from './interviews-api.service';

@Component({
  selector: 'app-interview-email',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, RouterLink, PlaceholderPaletteComponent],
  template: `
    <div class="flex flex-col gap-6">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Schedule &amp; Send Interview Email</h1>
        <a [routerLink]="['/posted-jobs', jobId(), 'shortlisted']" class="btn btn-neutral">
          Back to Shortlisted
        </a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading interview scheduler...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <!-- Candidate selection -->
          <div class="panel p-4 flex flex-col gap-3 h-fit">
            <h2 class="m-0 text-[15px] font-bold text-[var(--navy)]">
              Candidates ({{ selectedIds().size }} selected)
            </h2>
            <p class="m-0 text-[12px] text-[var(--muted)]">
              Eligible: Shortlisted or Interview Scheduled (reschedule).
            </p>
            <div class="flex flex-col divide-y divide-[var(--row-sep)]">
              @for (c of eligibleCandidates(); track c.id) {
                <label class="py-2 flex items-start gap-2.5 cursor-pointer text-[13px]">
                  <input
                    type="checkbox"
                    [checked]="selectedIds().has(c.id)"
                    (change)="toggleCandidate(c.id)"
                  />
                  <span>
                    <span class="block font-semibold text-[var(--navy)]">{{ c.fullName }}</span>
                    <span class="block text-[12px] text-[var(--muted)]">{{ c.email }} · {{ c.status }}</span>
                  </span>
                </label>
              } @empty {
                <div class="py-4 text-[13px] text-[var(--muted)]">
                  No Shortlisted or Interview Scheduled candidates found.
                </div>
              }
            </div>
          </div>

          <!-- Form -->
          <div class="lg:col-span-2 flex flex-col gap-4">
            <form [formGroup]="form" (ngSubmit)="send()" class="panel p-6 flex flex-col gap-4" novalidate>
              @if (googleNotConnectedError()) {
                <div role="alert" class="p-3 rounded-[4px] border border-[var(--warning)] bg-amber-50 flex flex-wrap items-center justify-between gap-2 text-[13px]">
                  <span>
                    <strong>Google Calendar is not connected.</strong> Connect Google in Setup or paste a manual Meet link below.
                  </span>
                  <a routerLink="/setup" [queryParams]="{ tab: 'google' }" class="btn btn-neutral !h-8 text-[12px]">
                    Open Google Setup
                  </a>
                </div>
              }

              @if (formError(); as err) {
                <div role="alert" class="p-3 rounded-[4px] border border-[var(--danger)] bg-red-50 text-[var(--danger)] text-[13px]">
                  {{ err }}
                </div>
              }

              <!-- Mode + Date + IST Time -->
              <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
                <div>
                  <label for="int-mode" class="block text-[13px] font-semibold mb-1">Mode</label>
                  <select id="int-mode" class="form-input" formControlName="mode">
                    <option value="Offline">Offline</option>
                    <option value="Online">Online</option>
                  </select>
                </div>
                <div>
                  <label for="int-date" class="block text-[13px] font-semibold mb-1">Date (IST)</label>
                  <input id="int-date" type="date" class="form-input" formControlName="interviewDate" />
                </div>
                <div>
                  <label for="int-start" class="block text-[13px] font-semibold mb-1">Start (IST)</label>
                  <input id="int-start" type="time" class="form-input" formControlName="startTimeIst" />
                </div>
                <div>
                  <label for="int-end" class="block text-[13px] font-semibold mb-1">End (IST)</label>
                  <input id="int-end" type="time" class="form-input" formControlName="endTimeIst" />
                </div>
              </div>

              @if (currentMode() === 'Offline') {
                <div>
                  <label for="int-address" class="block text-[13px] font-semibold mb-1">Office Address</label>
                  <input id="int-address" type="text" class="form-input" formControlName="address" />
                </div>
              } @else {
                <div class="p-3 rounded-[4px] border border-[var(--line)] bg-[var(--head)] flex flex-col gap-2">
                  <div class="text-[13px]">
                    <strong>Google Meet:</strong>
                    @if (googleStatus()?.connected) {
                      <span class="text-emerald-700 font-semibold">
                        Connected ({{ googleStatus()?.accountEmail }}) — one Meet link will be created automatically unless you paste one below.
                      </span>
                    } @else {
                      <span class="text-amber-700">
                        Not connected — paste a manual Meet link below or
                        <a routerLink="/setup" [queryParams]="{ tab: 'google' }" class="underline">connect Google in Setup</a>.
                      </span>
                    }
                  </div>
                  <div>
                    <label for="int-link" class="block text-[12px] font-semibold mb-1">Manual Meeting Link (optional when Google connected)</label>
                    <input
                      id="int-link"
                      type="url"
                      class="form-input"
                      formControlName="meetingLink"
                      placeholder="https://meet.google.com/abc-defg-hij"
                    />
                  </div>
                </div>
              }

              <div class="flex items-center justify-between pt-2 border-t border-[var(--line)]">
                <h2 class="m-0 text-[16px] font-bold text-[var(--navy)]">Email Content</h2>
                <button type="button" class="btn btn-neutral" (click)="loadInterviewTemplate()">
                  Load Interview Template
                </button>
              </div>

              <div>
                <label for="int-subject" class="block text-[13px] font-semibold mb-1">Subject</label>
                <input
                  id="int-subject"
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
                <label for="int-body" class="block text-[13px] font-semibold mb-1">Body HTML</label>
                <textarea
                  id="int-body"
                  rows="8"
                  class="form-input font-mono text-[13px]"
                  formControlName="bodyHtml"
                  (focus)="activeField.set('bodyHtml')"
                ></textarea>
              </div>

              <div class="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-[var(--line)]">
                <div class="flex items-center gap-2">
                  <select
                    aria-label="Candidate to preview"
                    class="form-input !w-auto"
                    [ngModel]="previewCandidateId()"
                    [ngModelOptions]="{ standalone: true }"
                    (ngModelChange)="previewCandidateId.set(+$event)"
                  >
                    @for (c of eligibleCandidates(); track c.id) {
                      <option [value]="c.id">{{ c.fullName }}</option>
                    }
                  </select>
                  <button
                    type="button"
                    class="btn btn-neutral"
                    [disabled]="previewing() || !previewCandidateId()"
                    (click)="previewForCandidate()"
                  >
                    {{ previewing() ? 'Previewing...' : 'Preview for Candidate' }}
                  </button>
                </div>

                <button
                  type="submit"
                  class="btn btn-primary"
                  [disabled]="sending() || selectedIds().size === 0"
                >
                  {{ sending() ? 'Scheduling...' : 'Send Interview Email (' + selectedIds().size + ')' }}
                </button>
              </div>
            </form>

            @if (previewResult(); as p) {
              <div class="panel p-5 flex flex-col gap-3">
                <h3 class="m-0 text-[15px] font-bold text-[var(--navy)]">Rendered Interview Preview</h3>
                <div class="text-[13px] border border-[var(--line)] rounded-[4px] p-3 bg-[var(--head)]">
                  <strong>Subject:</strong> {{ p.subject }}
                </div>
                <iframe
                  title="Interview Email Preview"
                  class="w-full min-h-[260px] border border-[var(--line)] rounded-[4px] bg-white"
                  sandbox=""
                  [srcdoc]="safePreviewHtml()"
                ></iframe>
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class InterviewEmailComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly postedApi = inject(PostedJobsApiService);
  private readonly setupApi = inject(SetupApiService);
  private readonly emailApi = inject(EmailApiService);
  private readonly interviewsApi = inject(InterviewsApiService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly toast = inject(ToastService);

  readonly jobId = signal(0);
  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly eligibleCandidates = signal<ApplicationRow[]>([]);
  readonly selectedIds = signal<Set<number>>(new Set());
  readonly placeholders = signal<PlaceholderInfo[]>([]);
  readonly googleStatus = signal<GoogleConnectionStatus | null>(null);
  readonly activeField = signal<'subject' | 'bodyHtml'>('bodyHtml');
  readonly previewCandidateId = signal(0);
  readonly previewing = signal(false);
  readonly sending = signal(false);
  readonly formError = signal<string | null>(null);
  readonly googleNotConnectedError = signal(false);
  readonly previewResult = signal<{ subject: string; bodyHtml: string } | null>(null);
  readonly currentMode = signal<InterviewMode>('Online');

  readonly safePreviewHtml = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(this.previewResult()?.bodyHtml ?? ''),
  );

  readonly form = this.fb.nonNullable.group({
    mode: ['Online' as InterviewMode, [Validators.required]],
    interviewDate: [this.defaultTomorrowDate(), [Validators.required]],
    startTimeIst: ['11:00', [Validators.required]],
    endTimeIst: ['11:45', [Validators.required]],
    address: [''],
    meetingLink: [''],
    subject: ['Interview invitation: {{job_title}} ({{job_id}})', [Validators.required]],
    bodyHtml: [
      '<p>Dear {{candidate_name}},</p><p>Your interview for <strong>{{job_title}}</strong> ({{job_id}}) is scheduled on {{interview_date}} at {{interview_time}} ({{interview_mode}}).</p><p>Where: {{interview_location}}</p><p>Regards,<br/>{{hr_name}}</p>',
      [Validators.required],
    ],
  });

  constructor() {
    this.form.controls.mode.valueChanges.subscribe((m) => this.currentMode.set(m));
  }

  ngOnInit(): void {
    this.jobId.set(Number(this.route.snapshot.paramMap.get('id')));
    const idsParam = this.route.snapshot.queryParamMap.get('ids');
    if (idsParam) {
      const parsed = idsParam.split(',').map((s) => Number(s.trim())).filter((n) => Number.isFinite(n) && n > 0);
      this.selectedIds.set(new Set(parsed));
    }
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.postedApi.listJobApplications(this.jobId()).subscribe({
      next: (res) => {
        const eligible = res.items.filter(
          (i) => i.status === 'Shortlisted' || i.status === 'InterviewScheduled',
        );
        this.eligibleCandidates.set(eligible);
        if (this.selectedIds().size === 0 && eligible.length > 0) {
          this.selectedIds.set(new Set(eligible.map((c) => c.id)));
        }
        if (eligible.length > 0) {
          const first = eligible.find((c) => this.selectedIds().has(c.id)) ?? eligible[0];
          this.previewCandidateId.set(first.id);
        }

        this.setupApi.getCompanyProfile().subscribe({
          next: (company) => {
            if (!this.form.controls.address.value && company.address) {
              this.form.controls.address.setValue(company.address);
            }
          },
        });

        this.interviewsApi.getGoogleStatus().subscribe({
          next: (gs) => this.googleStatus.set(gs),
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

  toggleCandidate(id: number): void {
    this.selectedIds.update((set) => {
      const next = new Set(set);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  loadInterviewTemplate(): void {
    this.emailApi.listTemplates().subscribe({
      next: (templates) => {
        const tpl = templates.find((t) => t.templateType === 'Interview');
        if (tpl) {
          this.form.patchValue({ subject: tpl.subject, bodyHtml: tpl.bodyHtml });
          this.toast.success('Loaded Interview template.');
        }
      },
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }

  insertToken(token: string): void {
    const field = this.activeField();
    const control = this.form.controls[field];
    const current = control.value ?? '';
    control.setValue(current + (current.length > 0 && !current.endsWith(' ') ? ' ' : '') + token);
  }

  previewForCandidate(): void {
    const appId = this.previewCandidateId();
    if (!appId) return;

    const raw = this.form.getRawValue();
    this.formError.set(null);
    this.previewing.set(true);
    this.interviewsApi
      .previewInterviewEmail(this.jobId(), {
        applicationId: appId,
        mode: raw.mode,
        interviewDate: raw.interviewDate,
        startTimeIst: raw.startTimeIst,
        endTimeIst: raw.endTimeIst,
        address: raw.address || null,
        meetingLink: raw.meetingLink || null,
        subject: raw.subject,
        bodyHtml: raw.bodyHtml,
      })
      .subscribe({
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

  send(): void {
    const ids = Array.from(this.selectedIds());
    if (ids.length === 0) {
      this.formError.set('Select at least one candidate.');
      return;
    }

    const raw = this.form.getRawValue();
    this.formError.set(null);
    this.googleNotConnectedError.set(false);
    this.sending.set(true);

    this.interviewsApi
      .scheduleInterview(this.jobId(), {
        applicationIds: ids,
        mode: raw.mode,
        interviewDate: raw.interviewDate,
        startTimeIst: raw.startTimeIst,
        endTimeIst: raw.endTimeIst,
        address: raw.mode === 'Offline' ? (raw.address || null) : null,
        meetingLink: raw.mode === 'Online' ? (raw.meetingLink || null) : null,
        subject: raw.subject,
        bodyHtml: raw.bodyHtml,
      })
      .subscribe({
        next: (res) => {
          this.sending.set(false);
          this.toast.success(`Scheduled interview and queued ${res.emailsQueued} email(s).`);
          void this.router.navigate(['/interviews']);
        },
        error: (err) => {
          this.sending.set(false);
          const parsed = extractApiError(err);
          if (parsed.code === 'GOOGLE_NOT_CONNECTED' || parsed.code === 'GOOGLE_CALENDAR_ERROR' || parsed.code === 'GOOGLE_RECONNECT_REQUIRED') {
            this.googleNotConnectedError.set(true);
          }
          this.formError.set(parsed.message);
          this.toast.error(parsed.message);
        },
      });
  }

  private defaultTomorrowDate(): string {
    const d = new Date();
    d.setDate(d.getDate() + 1);
    return d.toISOString().slice(0, 10);
  }
}
