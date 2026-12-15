import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { IstDatePipe, IstTimePipe } from '../../shared/pipes/ist-date.pipe';
import { PlaceholderPaletteComponent } from '../../shared/placeholder-palette/placeholder-palette.component';
import { ToastService } from '../../shared/toast/toast.service';
import { PostedJobsApiService, ShortlistedCandidate } from '../posted-jobs/posted-jobs-api.service';
import { EmailApiService, EmailLogItem, PlaceholderInfo } from './email-api.service';

@Component({
  selector: 'app-compose-email',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, RouterLink, PlaceholderPaletteComponent, IstDatePipe, IstTimePipe],
  template: `
    <div class="flex flex-col gap-6">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Compose Shortlist Email</h1>
        <a [routerLink]="['/posted-jobs', jobId(), 'shortlisted']" class="btn btn-neutral">
          Back to Shortlisted
        </a>
      </div>

      @if (emailNotConfigured()) {
        <div role="alert" class="panel p-4 border-[var(--warning)] bg-amber-50 flex items-center justify-between gap-4">
          <div class="text-[14px] text-[var(--navy)]">
            <strong>SMTP mailbox is not configured.</strong> Configure your company SMTP settings before sending shortlist emails.
          </div>
          <a routerLink="/setup" [queryParams]="{ tab: 'email' }" class="btn btn-primary shrink-0">
            Configure Email Settings
          </a>
        </div>
      }

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading shortlisted candidates...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <!-- Recipients list -->
          <div class="panel p-4 flex flex-col gap-3 h-fit">
            <h2 class="m-0 text-[15px] font-bold text-[var(--navy)]">
              Recipients ({{ selectedIds().size }} selected)
            </h2>
            <div class="flex flex-col divide-y divide-[var(--row-sep)]">
              @for (c of candidates(); track c.id) {
                <label class="py-2 flex items-start gap-2.5 cursor-pointer text-[13px]">
                  <input
                    type="checkbox"
                    [checked]="selectedIds().has(c.id)"
                    (change)="toggleCandidate(c.id)"
                  />
                  <span>
                    <span class="block font-semibold text-[var(--navy)]">{{ c.fullName }}</span>
                    <span class="block text-[12px] text-[var(--muted)]">{{ c.email }}</span>
                  </span>
                </label>
              } @empty {
                <div class="py-4 text-[13px] text-[var(--muted)]">No shortlisted candidates found.</div>
              }
            </div>
          </div>

          <!-- Composer + Preview -->
          <div class="lg:col-span-2 flex flex-col gap-4">
            <form [formGroup]="form" (ngSubmit)="send()" class="panel p-6 flex flex-col gap-4" novalidate>
              <div class="flex items-center justify-between gap-2">
                <h2 class="m-0 text-[16px] font-bold text-[var(--navy)]">Email Content</h2>
                <button type="button" class="btn btn-neutral" (click)="loadShortlistTemplate()">
                  Load Shortlist Template
                </button>
              </div>

              @if (formError(); as err) {
                <div role="alert" class="p-3 rounded-[4px] border border-[var(--danger)] bg-red-50 text-[var(--danger)] text-[13px]">
                  {{ err }}
                </div>
              }

              <div>
                <label for="compose-subject" class="block text-[13px] font-semibold mb-1">Subject</label>
                <input
                  id="compose-subject"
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
                <label for="compose-body" class="block text-[13px] font-semibold mb-1">Body HTML</label>
                <textarea
                  id="compose-body"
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
                    @for (c of candidates(); track c.id) {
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
                  {{ sending() ? 'Queuing...' : 'Send Bulk Email (' + selectedIds().size + ')' }}
                </button>
              </div>
            </form>

            @if (previewResult(); as p) {
              <div class="panel p-5 flex flex-col gap-3">
                <h3 class="m-0 text-[15px] font-bold text-[var(--navy)]">Rendered Candidate Preview</h3>
                <div class="text-[13px] border border-[var(--line)] rounded-[4px] p-3 bg-[var(--head)]">
                  <strong>Subject:</strong> {{ p.subject }}
                </div>
                <iframe
                  title="Candidate Email Preview"
                  class="w-full min-h-[260px] border border-[var(--line)] rounded-[4px] bg-white"
                  sandbox=""
                  [srcdoc]="safePreviewHtml()"
                ></iframe>
              </div>
            }
          </div>
        </div>

        <!-- Email Delivery Log -->
        <div class="panel p-6 flex flex-col gap-3">
          <div class="flex items-center justify-between">
            <h2 class="m-0 text-[16px] font-bold text-[var(--navy)]">Email Delivery Log</h2>
            <button type="button" class="btn btn-neutral" (click)="refreshLog()">Refresh Log</button>
          </div>

          <div class="overflow-x-auto">
            <table class="w-full border-collapse">
              <thead>
                <tr class="h-[40px] border-b border-[var(--line-strong)] text-left text-[12px] uppercase tracking-wider">
                  <th class="px-3">Recipient</th>
                  <th class="px-3">Type</th>
                  <th class="px-3">Subject</th>
                  <th class="px-3">Status</th>
                  <th class="px-3">Attempts</th>
                  <th class="px-3">Queued (IST)</th>
                  <th class="px-3 text-right">Action</th>
                </tr>
              </thead>
              <tbody>
                @for (row of emailLog(); track row.id) {
                  <tr class="h-[44px] border-b border-[var(--row-sep)] text-[13px]">
                    <td class="px-3">{{ row.toEmail }}</td>
                    <td class="px-3">{{ row.emailType }}</td>
                    <td class="px-3">{{ row.subject }}</td>
                    <td class="px-3">
                      <span
                        class="px-2 py-0.5 rounded-[4px] text-[12px] font-semibold"
                        [class.bg-emerald-50]="row.status === 'Sent'"
                        [class.text-emerald-700]="row.status === 'Sent'"
                        [class.bg-red-50]="row.status === 'Failed'"
                        [class.text-red-700]="row.status === 'Failed'"
                        [class.bg-slate-100]="row.status === 'Queued' || row.status === 'Sending'"
                      >
                        {{ row.status }}
                      </span>
                      @if (row.lastError) {
                        <div class="text-[11px] text-[var(--danger)]">{{ row.lastError }}</div>
                      }
                    </td>
                    <td class="px-3">{{ row.attempts }}</td>
                    <td class="px-3">{{ row.queuedAt | istDate }} {{ row.queuedAt | istTime }}</td>
                    <td class="px-3 text-right">
                      @if (row.status === 'Failed') {
                        <button type="button" class="btn btn-neutral !h-8 !px-3 text-[12px]" (click)="retry(row.id)">
                          Retry
                        </button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="px-3 py-6 text-center text-[var(--muted)] text-[13px]">No queued or sent emails yet.</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }
    </div>
  `,
})
export class ComposeEmailComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly postedApi = inject(PostedJobsApiService);
  private readonly emailApi = inject(EmailApiService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly toast = inject(ToastService);

  readonly jobId = signal(0);
  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly candidates = signal<ShortlistedCandidate[]>([]);
  readonly selectedIds = signal<Set<number>>(new Set());
  readonly placeholders = signal<PlaceholderInfo[]>([]);
  readonly activeField = signal<'subject' | 'bodyHtml'>('bodyHtml');
  readonly previewCandidateId = signal<number>(0);
  readonly previewing = signal(false);
  readonly sending = signal(false);
  readonly emailNotConfigured = signal(false);
  readonly formError = signal<string | null>(null);
  readonly previewResult = signal<{ subject: string; bodyHtml: string } | null>(null);
  readonly emailLog = signal<EmailLogItem[]>([]);

  readonly safePreviewHtml = computed<SafeHtml>(() =>
    this.sanitizer.bypassSecurityTrustHtml(this.previewResult()?.bodyHtml ?? ''),
  );

  readonly form = this.fb.nonNullable.group({
    subject: ['Shortlisted for {{job_title}} ({{job_id}}) — {{company_name}}', [Validators.required]],
    bodyHtml: ['<p>Dear {{candidate_name}},</p><p>Congratulations on being shortlisted for {{job_title}} at {{company_name}}.</p>', [Validators.required]],
  });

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

    this.postedApi.listShortlisted(this.jobId()).subscribe({
      next: (rows) => {
        this.candidates.set(rows);
        if (this.selectedIds().size === 0 && rows.length > 0) {
          this.selectedIds.set(new Set(rows.map((r) => r.id)));
        }
        if (rows.length > 0) {
          const firstSelected = rows.find((r) => this.selectedIds().has(r.id)) ?? rows[0];
          this.previewCandidateId.set(firstSelected.id);
        }

        this.emailApi.getPlaceholders().subscribe({
          next: (phs) => {
            this.placeholders.set(phs);
            this.loading.set(false);
            this.refreshLog();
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
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  }

  loadShortlistTemplate(): void {
    this.emailApi.listTemplates().subscribe({
      next: (templates) => {
        const shortlist = templates.find((t) => t.templateType === 'Shortlist');
        if (shortlist) {
          this.form.setValue({
            subject: shortlist.subject,
            bodyHtml: shortlist.bodyHtml,
          });
          this.toast.success('Loaded Shortlist email template.');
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
    if (!appId) {
      return;
    }

    this.formError.set(null);
    this.previewing.set(true);
    const { subject, bodyHtml } = this.form.getRawValue();
    this.emailApi.previewShortlistEmail(this.jobId(), { applicationId: appId, subject, bodyHtml }).subscribe({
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
      this.formError.set('Select at least one shortlisted candidate.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.formError.set('Subject and Body HTML are required.');
      return;
    }

    this.formError.set(null);
    this.emailNotConfigured.set(false);
    this.sending.set(true);
    const { subject, bodyHtml } = this.form.getRawValue();

    this.emailApi.sendShortlistEmails(this.jobId(), { applicationIds: ids, subject, bodyHtml }).subscribe({
      next: (queued) => {
        this.sending.set(false);
        this.toast.success(`Queued ${queued.length} shortlist email(s).`);
        this.refreshLog();
      },
      error: (err) => {
        this.sending.set(false);
        const parsed = extractApiError(err);
        if (parsed.code === 'EMAIL_NOT_CONFIGURED') {
          this.emailNotConfigured.set(true);
        }
        this.formError.set(parsed.message);
        this.toast.error(parsed.message);
      },
    });
  }

  refreshLog(): void {
    this.emailApi.listEmails().subscribe({
      next: (rows) => this.emailLog.set(rows),
    });
  }

  retry(outboxId: number): void {
    this.emailApi.retryEmail(outboxId).subscribe({
      next: (updated) => {
        this.emailLog.update((rows) => rows.map((r) => (r.id === outboxId ? updated : r)));
        this.toast.success('Email re-queued for delivery.');
      },
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }
}
