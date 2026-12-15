import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { EvaluationAndOnboardingApiService, EvaluationJobCard } from './evaluation-onboarding-api.service';

@Component({
  selector: 'app-evaluation-jobs',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <div class="flex flex-col gap-4">
      <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Interview Evaluation</h1>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading evaluation jobs...</div>
      } @else if (error(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5">
          @for (card of cards(); track card.jobId) {
            <article class="bg-white border border-[#E6E8EC] rounded-[6px] p-5 shadow-[0_1px_3px_rgba(16,24,40,0.08)] flex flex-col gap-3">
              <div class="flex items-center justify-between gap-2">
                <span class="text-[18px] font-bold text-[var(--navy)]">{{ card.jobCode }}</span>
                <span
                  class="px-2.5 py-0.5 rounded-[4px] text-[12px] font-bold text-white"
                  [class.bg-[var(--success)]]="card.status === 'OPEN'"
                  [class.bg-[var(--muted)]]="card.status !== 'OPEN'"
                >
                  {{ card.status }}
                </span>
              </div>

              <div class="text-[15px] font-semibold text-[var(--ink)]">{{ card.jobTitle }}</div>
              <div class="text-[13px] text-[var(--muted)]">
                Vacancies: <strong class="text-[var(--ink)]">{{ card.vacancies }}</strong> ·
                Hired: <strong class="text-[var(--ink)]">{{ card.hiredCount }}</strong> ·
                Interview Scheduled: <strong class="text-[var(--ink)]">{{ card.interviewScheduledCount }}</strong>
              </div>

              <div class="flex justify-end pt-2">
                <a [routerLink]="['/evaluation', card.jobId]" class="btn btn-primary">
                  Evaluate ({{ card.interviewScheduledCount }})
                </a>
              </div>
            </article>
          } @empty {
            <div class="col-span-full panel p-8 text-center text-[var(--muted)]">
              No posted jobs available for evaluation yet.
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class EvaluationJobsComponent implements OnInit {
  private readonly api = inject(EvaluationAndOnboardingApiService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly cards = signal<EvaluationJobCard[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listEvaluationJobs().subscribe({
      next: (rows) => {
        this.cards.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
