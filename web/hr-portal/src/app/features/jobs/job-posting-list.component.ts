import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { DataTableColumn, DataTableComponent } from '../../shared/data-table/data-table.component';
import { ConfirmDialogComponent } from '../../shared/dialog/confirm-dialog.component';
import { IstDatePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import { JobPlatform, JobsApiService, JobSummaryAdmin } from './jobs-api.service';

const PLATFORM_LABELS: Record<JobPlatform, string> = {
  CAREER_PAGE: 'Career Page',
  LINKEDIN: 'LinkedIn',
  NAUKRI: 'Naukri.com',
};

@Component({
  selector: 'app-job-posting-list',
  standalone: true,
  imports: [CommonModule, RouterLink, DataTableComponent, ConfirmDialogComponent],
  template: `
    <div class="flex flex-col gap-4">
      <div class="flex items-center justify-end">
        <a routerLink="/jobs/new" class="btn btn-brand">Post a Job</a>
      </div>

      <app-data-table
        [columns]="columns"
        [rows]="jobs()"
        [loading]="loading()"
        [error]="error()"
        emptyMessage="No jobs posted yet. Click Post a Job to create your first listing."
        exportFileName="jobs.csv"
        (retry)="loadJobs()"
      >
        <ng-template #rowActions let-row>
          <div class="flex items-center gap-2 relative">
            <a
              [routerLink]="['/jobs', row.id, 'preview']"
              class="text-[var(--brand)] inline-flex items-center justify-center w-7 h-7"
              [attr.aria-label]="'View ' + row.jobCode"
              title="Preview"
            >
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
                <circle cx="12" cy="12" r="3" />
              </svg>
            </a>

            <button
              type="button"
              class="bg-transparent border-0 text-[var(--ink)] cursor-pointer w-7 h-7 inline-flex items-center justify-center"
              [attr.aria-label]="'Actions for ' + row.jobCode"
              (click)="toggleMenu(row.id)"
            >
              ⋯
            </button>

            @if (openMenuJobId() === row.id) {
              <div class="absolute right-0 top-7 z-30 w-40 bg-white border border-[var(--line-strong)] rounded-[2px] shadow-md py-1">
                <a
                  [routerLink]="['/jobs', row.id, 'preview']"
                  class="block px-3 py-1.5 text-[13px] text-[var(--ink)] no-underline hover:bg-[var(--row-hover)]"
                >
                  View
                </a>
                @if (row.status !== 'CLOSED') {
                  <a
                    [routerLink]="['/jobs', row.id, 'edit']"
                    class="block px-3 py-1.5 text-[13px] text-[var(--ink)] no-underline hover:bg-[var(--row-hover)]"
                  >
                    Edit
                  </a>
                }
                @if (row.status === 'OPEN') {
                  <button
                    type="button"
                    class="w-full text-left px-3 py-1.5 text-[13px] text-[var(--danger)] bg-transparent border-0 cursor-pointer hover:bg-[var(--row-hover)]"
                    (click)="promptClose(row)"
                  >
                    Close job
                  </button>
                }
                <a
                  [routerLink]="['/jobs', row.id, 'platforms']"
                  class="block px-3 py-1.5 text-[13px] text-[var(--ink)] no-underline hover:bg-[var(--row-hover)]"
                >
                  Platform Posting
                </a>
              </div>
            }
          </div>
        </ng-template>
      </app-data-table>
    </div>

    <app-confirm-dialog
      [open]="closingJob() !== null"
      title="Close Job"
      [message]="'Close ' + (closingJob()?.jobCode ?? '') + ' (' + (closingJob()?.title ?? '') + ')? Closed jobs stop accepting applications and cannot be reopened.'"
      confirmLabel="Close job"
      (confirmed)="confirmClose()"
      (cancelled)="closingJob.set(null)"
    />
  `,
})
export class JobPostingListComponent implements OnInit {
  private readonly jobsApi = inject(JobsApiService);
  private readonly toast = inject(ToastService);
  private readonly datePipe = new IstDatePipe();

  readonly jobs = signal<JobSummaryAdmin[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly openMenuJobId = signal<number | null>(null);
  readonly closingJob = signal<JobSummaryAdmin | null>(null);

  readonly columns: DataTableColumn<JobSummaryAdmin>[] = [
    { key: 'jobCode', label: 'JOB CODE', isCode: true, width: '110px' },
    {
      key: 'postingDate',
      label: 'POSTING DATE',
      width: '125px',
      formatter: (r) => this.datePipe.transform(r.postingDate),
    },
    { key: 'title', label: 'TITLE', width: '180px' },
    { key: 'department', label: 'DEPARTMENT', width: '130px' },
    { key: 'designation', label: 'DESIGNATION', width: '130px' },
    { key: 'location', label: 'LOCATION', width: '120px' },
    { key: 'yearsOfExperience', label: 'EXPERIENCE', width: '120px' },
    { key: 'vacancies', label: 'VACANCIES', width: '100px' },
    {
      key: 'platforms',
      label: 'PLATFORMS',
      width: '180px',
      formatter: (r) => r.platforms.map((p) => PLATFORM_LABELS[p] ?? p).join(', '),
    },
    { key: 'status', label: 'STATUS', width: '100px' },
  ];

  ngOnInit(): void {
    this.loadJobs();
  }

  loadJobs(): void {
    this.loading.set(true);
    this.error.set(null);
    this.jobsApi.listJobs().subscribe({
      next: (rows) => {
        this.jobs.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  toggleMenu(id: number): void {
    this.openMenuJobId.set(this.openMenuJobId() === id ? null : id);
  }

  promptClose(job: JobSummaryAdmin): void {
    this.openMenuJobId.set(null);
    this.closingJob.set(job);
  }

  confirmClose(): void {
    const job = this.closingJob();
    if (!job) {
      return;
    }

    this.jobsApi.closeJob(job.id).subscribe({
      next: () => {
        this.closingJob.set(null);
        this.toast.success(`${job.jobCode} closed.`);
        this.loadJobs();
      },
      error: (err) => {
        this.closingJob.set(null);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
