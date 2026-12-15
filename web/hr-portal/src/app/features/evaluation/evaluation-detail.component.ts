import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { ConfirmDialogComponent } from '../../shared/dialog/confirm-dialog.component';
import { ToastService } from '../../shared/toast/toast.service';
import { PostedJobsApiService } from '../posted-jobs/posted-jobs-api.service';
import {
  EvaluationAndOnboardingApiService,
  EvaluationCandidate,
  EvaluationJobDetail,
} from './evaluation-onboarding-api.service';

@Component({
  selector: 'app-evaluation-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, ConfirmDialogComponent],
  template: `
    <div class="flex flex-col gap-4">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">
          @if (detail(); as d) {
            {{ d.jobCode }} — {{ d.jobTitle }} Evaluation
          } @else {
            Candidate Evaluation
          }
        </h1>
        <a routerLink="/evaluation" class="btn btn-neutral">Back to Evaluation Jobs</a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading candidates...</div>
      } @else if (error(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else if (detail(); as d) {
        @if (d.vacancyWarning) {
          <div role="status" class="panel p-4 border-[var(--warning)] bg-amber-50 text-[13px] text-[var(--navy)]">
            <strong>Vacancy Notice:</strong> {{ d.hiredCount }} of {{ d.vacancies }} vacancy slot(s) already filled.
            Additional hires are still permitted if approved.
          </div>
        }

        <div class="panel overflow-x-auto">
          <table class="w-full border-collapse">
            <thead>
              <tr class="h-[44px] border-b border-[var(--line-strong)] text-left text-[12px] uppercase tracking-wider">
                <th class="px-3">Reference</th>
                <th class="px-3">Candidate</th>
                <th class="px-3">Experience</th>
                <th class="px-3">Rating (1–5) &amp; Notes</th>
                <th class="px-3 text-right">Decision</th>
              </tr>
            </thead>
            <tbody>
              @for (c of d.candidates; track c.applicationId) {
                <tr class="border-b border-[var(--row-sep)] hover:bg-[var(--row-hover)] text-[13px]">
                  <td class="px-3 font-bold text-[var(--navy)]">{{ c.applicationCode }}</td>
                  <td class="px-3">
                    <div class="font-semibold">{{ c.fullName }}</div>
                    <div class="text-[12px] text-[var(--muted)]">{{ c.email }}</div>
                  </td>
                  <td class="px-3">{{ c.totalExperienceYears }} yrs</td>
                  <td class="px-3 py-2">
                    <div class="flex flex-wrap items-center gap-2">
                      <select
                        [attr.aria-label]="'Rating for ' + c.fullName"
                        class="form-input !w-20 !h-8 text-[12px]"
                        [ngModel]="c.evaluationRating ?? ''"
                        (ngModelChange)="onRatingChange(c, $event)"
                      >
                        <option value="">--</option>
                        <option [ngValue]="1">1</option>
                        <option [ngValue]="2">2</option>
                        <option [ngValue]="3">3</option>
                        <option [ngValue]="4">4</option>
                        <option [ngValue]="5">5</option>
                      </select>
                      <input
                        type="text"
                        [attr.aria-label]="'Evaluation note for ' + c.fullName"
                        class="form-input !w-48 !h-8 text-[12px]"
                        placeholder="Optional note..."
                        [ngModel]="c.evaluationNote ?? ''"
                        (ngModelChange)="c.evaluationNote = $event"
                      />
                      <button
                        type="button"
                        class="btn btn-neutral !h-8 !px-2.5 text-[12px]"
                        (click)="saveNote(c)"
                      >
                        Save Note
                      </button>
                    </div>
                  </td>
                  <td class="px-3 text-right">
                    <div class="inline-flex gap-2">
                      <a
                        [routerLink]="['/evaluation', d.jobId, 'offer', c.applicationId]"
                        class="btn btn-primary !h-8 !px-3 text-[12px]"
                      >
                        Hire
                      </a>
                      <button
                        type="button"
                        class="btn btn-danger !h-8 !px-3 text-[12px]"
                        (click)="openReject(c)"
                      >
                        Reject
                      </button>
                    </div>
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="5" class="px-4 py-8 text-center text-[var(--muted)]">
                    No candidates currently in Interview Scheduled for this job.
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <app-confirm-dialog
        [open]="rejectTarget() !== null"
        title="Reject Candidate"
        [message]="'Reject ' + (rejectTarget()?.fullName ?? '') + '? Rejection is final and sends no email.'"
        confirmLabel="Reject Candidate"
        [destructive]="true"
        (cancelled)="rejectTarget.set(null)"
        (confirmed)="confirmReject()"
      />
    </div>
  `,
})
export class EvaluationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly evalApi = inject(EvaluationAndOnboardingApiService);
  private readonly postedApi = inject(PostedJobsApiService);
  private readonly toast = inject(ToastService);

  private jobId = 0;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly detail = signal<EvaluationJobDetail | null>(null);
  readonly rejectTarget = signal<EvaluationCandidate | null>(null);

  ngOnInit(): void {
    this.jobId = Number(this.route.snapshot.paramMap.get('jobId'));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.evalApi.getJobEvaluation(this.jobId).subscribe({
      next: (d) => {
        this.detail.set(d);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  onRatingChange(c: EvaluationCandidate, value: number | string): void {
    c.evaluationRating = value === '' ? null : Number(value);
  }

  saveNote(c: EvaluationCandidate): void {
    this.evalApi.saveEvaluationNotes(c.applicationId, c.evaluationRating, c.evaluationNote).subscribe({
      next: () => this.toast.success('Evaluation note saved.'),
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }

  openReject(c: EvaluationCandidate): void {
    this.rejectTarget.set(c);
  }

  confirmReject(): void {
    const target = this.rejectTarget();
    if (!target) return;
    this.postedApi.reject(target.applicationId, 'Rejected during interview evaluation').subscribe({
      next: () => {
        this.rejectTarget.set(null);
        this.toast.success('Candidate rejected.');
        this.load();
      },
      error: (err: unknown) => {
        this.rejectTarget.set(null);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
