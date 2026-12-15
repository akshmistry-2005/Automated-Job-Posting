import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { ConfirmDialogComponent } from '../../shared/dialog/confirm-dialog.component';
import { IstDatePipe, IstTimePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import { CandidateDetail, PostedJobsApiService } from '../posted-jobs/posted-jobs-api.service';

@Component({
  selector: 'app-candidate-details',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, IstDatePipe, IstTimePipe, ConfirmDialogComponent],
  template: `
    <div class="panel p-6 max-w-5xl">
      @if (loading()) {
        <div class="py-8 text-[var(--muted)]">Loading candidate details...</div>
      } @else if (error(); as err) {
        <div class="py-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <a routerLink="/posted-jobs" class="btn btn-neutral">Back to Posted Jobs</a>
        </div>
      } @else if (candidate(); as c) {
        <div class="flex flex-wrap items-start justify-between gap-4 border-b border-[var(--line)] pb-4 mb-6">
          <div>
            <div class="flex items-center gap-3 mb-1">
              <span class="text-[18px] font-bold text-[var(--navy)]">{{ c.applicationCode }}</span>
              <span
                class="badge"
                [class.badge-success]="c.status === 'Hired' || c.status === 'Shortlisted'"
                [class.badge-warning]="c.status === 'Applied' || c.status === 'InterviewScheduled'"
                [class.badge-danger]="c.status === 'Rejected'"
              >
                {{ c.status }}
              </span>
            </div>
            <h2 class="m-0 text-[22px] font-bold text-[var(--ink)]">{{ c.fullName }}</h2>
            <div class="text-[13px] text-[var(--muted)] mt-1">
              Applied for <strong>{{ c.jobCode }} — {{ c.jobTitle }}</strong>
            </div>
          </div>

          <button type="button" class="btn btn-danger" (click)="confirmDeleteOpen.set(true)">
            Delete Applicant
          </button>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 gap-4 mb-6 text-[14px]">
          <div><strong>Email:</strong> {{ c.email }}</div>
          <div><strong>Total Experience:</strong> {{ c.totalExperienceYears }} years</div>
          <div><strong>Source:</strong> {{ c.sourceLabel }}</div>
          <div><strong>Applied On:</strong> {{ c.createdAt | istDate }} {{ c.createdAt | istTime }}</div>
          <div class="md:col-span-2"><strong>Skills:</strong> {{ c.skills }}</div>
          <div><strong>UTM Source / Medium / Campaign:</strong> {{ c.utmSource || '-' }} / {{ c.utmMedium || '-' }} / {{ c.utmCampaign || '-' }}</div>
          <div><strong>Consent Accepted:</strong> {{ c.consentAcceptedAt | istDate }} {{ c.consentAcceptedAt | istTime }}</div>
        </div>

        <!-- Documents -->
        <div class="border border-[var(--line)] rounded-[4px] p-4 mb-6 bg-[var(--head)] flex flex-wrap items-center gap-4">
          <a [href]="api.resumeUrl(c.id)" target="_blank" rel="noopener" class="btn btn-neutral">
            Open Resume ({{ c.resumeFileName }})
          </a>
          <a [href]="api.coverLetterUrl(c.id)" target="_blank" rel="noopener" class="btn btn-neutral">
            Open Cover Letter ({{ c.coverLetterFileName }})
          </a>
        </div>

        <!-- Status History -->
        <div class="mb-6">
          <h3 class="m-0 text-[16px] font-bold text-[var(--navy)] mb-3">Status History</h3>
          <div class="border border-[var(--line)] divide-y divide-[var(--row-sep)]">
            @for (item of c.history; track $index) {
              <div class="px-4 py-3 flex flex-wrap items-center justify-between gap-2 text-[13px]">
                <div>
                  <strong>{{ item.fromStatus || '(new)' }} → {{ item.toStatus }}</strong>
                  @if (item.note) {
                    <span class="text-[var(--muted)] ml-2">— {{ item.note }}</span>
                  }
                </div>
                <div class="text-[var(--muted)]">
                  By {{ item.changedBy }} · {{ item.changedAt | istDate }} {{ item.changedAt | istTime }}
                </div>
              </div>
            }
          </div>
        </div>

        <!-- Reject optional note box -->
        @if (rejectDialogOpen()) {
          <div class="border border-[var(--danger)] rounded-[4px] p-4 mb-6 bg-[#FEF2F2]">
            <label for="reject-note" class="block text-[13px] font-semibold mb-1">Optional Rejection Note (internal only, no email sent)</label>
            <input id="reject-note" type="text" class="form-input mb-3" [(ngModel)]="rejectNote" />
            <div class="flex justify-end gap-2">
              <button type="button" class="btn btn-neutral" (click)="rejectDialogOpen.set(false)">Cancel</button>
              <button type="button" class="btn btn-danger" [disabled]="acting()" (click)="confirmReject()">Confirm Reject</button>
            </div>
          </div>
        }

        <!-- Footer actions -->
        <div class="flex flex-wrap justify-end gap-3 pt-4 border-t border-[var(--line)]">
          <a [routerLink]="['/posted-jobs', c.jobId, 'applications']" class="btn btn-neutral">Close</a>

          @if (c.status === 'Applied') {
            <button type="button" class="btn btn-primary" [disabled]="acting()" (click)="shortlistCandidate()">
              Shortlist Candidate
            </button>
          }

          @if (c.status !== 'Rejected' && c.status !== 'Hired') {
            <button type="button" class="btn btn-danger" [disabled]="acting()" (click)="rejectDialogOpen.set(true)">
              Reject
            </button>
          }
        </div>
      }
    </div>

    <app-confirm-dialog
      [open]="confirmDeleteOpen()"
      title="Delete Applicant"
      message="Permanently delete this applicant, their status history, and their uploaded PDF files? This cannot be undone."
      confirmLabel="Delete permanently"
      (confirmed)="deleteCandidate()"
      (cancelled)="confirmDeleteOpen.set(false)"
    />
  `,
})
export class CandidateDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly api = inject(PostedJobsApiService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly acting = signal(false);
  readonly error = signal<string | null>(null);
  readonly candidate = signal<CandidateDetail | null>(null);
  readonly rejectDialogOpen = signal(false);
  readonly confirmDeleteOpen = signal(false);
  rejectNote = '';

  private applicationId = 0;

  ngOnInit(): void {
    this.applicationId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getCandidateDetails(this.applicationId).subscribe({
      next: (data) => {
        this.candidate.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  shortlistCandidate(): void {
    this.acting.set(true);
    this.api.shortlist(this.applicationId).subscribe({
      next: (updated) => {
        this.candidate.set(updated);
        this.acting.set(false);
        this.toast.success(`${updated.fullName} shortlisted.`);
      },
      error: (err) => {
        this.acting.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  confirmReject(): void {
    this.acting.set(true);
    this.api.reject(this.applicationId, this.rejectNote).subscribe({
      next: (updated) => {
        this.candidate.set(updated);
        this.rejectDialogOpen.set(false);
        this.acting.set(false);
        this.toast.success(`${updated.fullName} marked as Rejected.`);
      },
      error: (err) => {
        this.acting.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  deleteCandidate(): void {
    const current = this.candidate();
    if (!current) return;

    this.acting.set(true);
    this.api.deleteApplication(this.applicationId).subscribe({
      next: () => {
        this.confirmDeleteOpen.set(false);
        this.acting.set(false);
        this.toast.success('Applicant and files permanently deleted.');
        void this.router.navigate(['/posted-jobs', current.jobId, 'applications']);
      },
      error: (err) => {
        this.confirmDeleteOpen.set(false);
        this.acting.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
