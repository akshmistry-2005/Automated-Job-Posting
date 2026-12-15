import { A11yModule } from '@angular/cdk/a11y';
import { CommonModule } from '@angular/common';
import { Component, HostListener, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { JobCardComponent, JobCardModel } from '../../shared/job-card/job-card.component';
import { JobPlatform } from '../jobs/jobs-api.service';
import { PostedJobCard, PostedJobsApiService } from './posted-jobs-api.service';

const PLATFORM_LABELS: Record<JobPlatform, string> = {
  CAREER_PAGE: 'Career Page',
  LINKEDIN: 'LinkedIn',
  NAUKRI: 'Naukri.com',
};

@Component({
  selector: 'app-posted-jobs',
  standalone: true,
  imports: [CommonModule, RouterLink, A11yModule, JobCardComponent],
  template: `
    @if (loading()) {
      <div class="grid grid-cols-1 min-[900px]:grid-cols-2 xl:grid-cols-3 gap-5">
        @for (s of [1, 2, 3]; track s) {
          <div class="h-64 bg-white border border-[var(--line)] rounded-[6px] animate-pulse p-5"></div>
        }
      </div>
    } @else if (error(); as err) {
      <div class="panel p-8 text-center">
        <div class="text-[var(--danger)] mb-3">{{ err }}</div>
        <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
      </div>
    } @else if (cards().length === 0) {
      <div class="panel p-8 text-center">
        <p class="text-[var(--muted)] m-0 mb-4">No confirmed jobs yet. Confirm a job on Job Posting to view applications.</p>
        <a routerLink="/jobs" class="btn btn-primary">Go to Job Posting</a>
      </div>
    } @else {
      <div class="grid grid-cols-1 min-[900px]:grid-cols-2 xl:grid-cols-3 gap-5">
        @for (card of cards(); track card.id) {
          <app-job-card [job]="toCardModel(card)" (viewJd)="selectedJd.set(card)" />
        }
      </div>
    }

    @if (selectedJd(); as jd) {
      <div class="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" (click)="selectedJd.set(null)">
        <div
          cdkTrapFocus
          cdkTrapFocusAutoCapture
          role="dialog"
          aria-modal="true"
          [attr.aria-label]="'Job Description for ' + jd.jobCode"
          class="w-full max-w-2xl max-h-[85vh] overflow-y-auto bg-white border border-[var(--line)] rounded-[6px] p-6 shadow-lg"
          (click)="$event.stopPropagation()"
        >
          <div class="flex items-center justify-between border-b border-[var(--line)] pb-3 mb-4">
            <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">{{ jd.jobCode }} — {{ jd.title }}</h2>
            <button type="button" class="btn btn-neutral !h-8 !px-3" (click)="selectedJd.set(null)">Close</button>
          </div>
          <div class="text-[14px] leading-relaxed" [innerHTML]="jd.descriptionHtml"></div>
        </div>
      </div>
    }
  `,
})
export class PostedJobsComponent implements OnInit {
  private readonly api = inject(PostedJobsApiService);

  readonly cards = signal<PostedJobCard[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly selectedJd = signal<PostedJobCard | null>(null);

  ngOnInit(): void {
    this.load();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.selectedJd()) {
      this.selectedJd.set(null);
    }
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listPostedJobs().subscribe({
      next: (data) => {
        this.cards.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  toCardModel(card: PostedJobCard): JobCardModel {
    return {
      id: card.id,
      jobCode: card.jobCode,
      status: card.status,
      title: card.title,
      location: card.location,
      platformsLabel: card.platforms.map((p) => PLATFORM_LABELS[p] ?? p).join(', '),
      postingDate: card.postingDate,
      vacancies: card.vacancies,
      shortlistedCount: card.shortlistedCount,
      totalApplications: card.totalApplications,
    };
  }
}
