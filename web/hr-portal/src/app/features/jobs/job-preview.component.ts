import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { IstDatePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import { JobDetailAdmin, JobPlatform, JobsApiService } from './jobs-api.service';

const PLATFORM_LABELS: Record<JobPlatform, string> = {
  CAREER_PAGE: 'Career Page',
  LINKEDIN: 'LinkedIn',
  NAUKRI: 'Naukri.com',
};

@Component({
  selector: 'app-job-preview',
  standalone: true,
  imports: [CommonModule, RouterLink, IstDatePipe],
  template: `
    <div class="panel p-6 max-w-4xl">
      @if (loading()) {
        <div class="py-8 text-[var(--muted)]">Loading preview...</div>
      } @else if (error(); as err) {
        <div class="py-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <a routerLink="/jobs" class="btn btn-neutral">Back to Jobs</a>
        </div>
      } @else if (job(); as j) {
        <div class="flex items-start justify-between gap-4 border-b border-[var(--line)] pb-4 mb-6">
          <div>
            <div class="flex items-center gap-3 mb-1">
              <span class="text-[18px] font-bold text-[var(--navy)]">{{ j.jobCode }}</span>
              <span
                class="badge"
                [class.badge-success]="j.status === 'OPEN'"
                [class.badge-warning]="j.status === 'DRAFT'"
                [class.badge-neutral]="j.status === 'CLOSED'"
              >
                {{ j.status }}
              </span>
            </div>
            <h2 class="m-0 text-[22px] font-bold text-[var(--ink)]">{{ j.title }}</h2>
          </div>

          <div class="text-[13px] text-[var(--muted)]">
            Posted Date: <strong class="text-[var(--ink)]">{{ j.postingDate | istDate }}</strong>
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4 mb-6 text-[14px]">
          <div><strong>Department:</strong> {{ j.department }}</div>
          <div><strong>Designation:</strong> {{ j.designation }}</div>
          <div><strong>Location:</strong> {{ j.location }}</div>
          <div><strong>Experience:</strong> {{ j.yearsOfExperience }}</div>
          <div><strong>Vacancies:</strong> {{ j.vacancies }}</div>
          <div><strong>Platforms:</strong> {{ formatPlatforms(j.platforms) }}</div>
        </div>

        <div class="mb-6">
          <div class="text-[13px] font-semibold mb-2">Skills</div>
          <div class="flex flex-wrap gap-2">
            @for (skill of j.skills; track skill) {
              <span class="px-2.5 py-1 bg-[var(--head)] border border-[var(--line)] rounded-[4px] text-[13px]">
                {{ skill }}
              </span>
            }
          </div>
        </div>

        <div class="mb-6">
          <div class="text-[13px] font-semibold mb-2">Job Description</div>
          <div class="p-4 border border-[var(--line)] rounded-[4px] bg-white" [innerHTML]="j.descriptionHtml"></div>
        </div>

        <div class="flex justify-end gap-3 pt-4 border-t border-[var(--line)]">
          @if (j.status !== 'CLOSED') {
            <a [routerLink]="['/jobs', j.id, 'edit']" class="btn btn-neutral">Back to edit</a>
          } @else {
            <a routerLink="/jobs" class="btn btn-neutral">Back to Jobs</a>
          }
          @if (j.status === 'DRAFT') {
            <button type="button" class="btn btn-primary" [disabled]="confirming()" (click)="confirmAndPost()">
              {{ confirming() ? 'Posting...' : 'Confirm and Post' }}
            </button>
          }
        </div>
      }
    </div>
  `,
})
export class JobPreviewComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly jobsApi = inject(JobsApiService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly confirming = signal(false);
  readonly error = signal<string | null>(null);
  readonly job = signal<JobDetailAdmin | null>(null);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.jobsApi.getPreview(id).subscribe({
      next: (data) => {
        this.job.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  formatPlatforms(platforms: JobPlatform[]): string {
    return platforms.map((p) => PLATFORM_LABELS[p] ?? p).join(', ');
  }

  confirmAndPost(): void {
    const current = this.job();
    if (!current) {
      return;
    }

    this.confirming.set(true);
    this.jobsApi.confirmJob(current.id).subscribe({
      next: () => {
        this.confirming.set(false);
        this.toast.success(`${current.jobCode} posted successfully.`);
        void this.router.navigate(['/jobs']);
      },
      error: (err) => {
        this.confirming.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
