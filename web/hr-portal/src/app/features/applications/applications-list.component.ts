import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { DataTableColumn, DataTableComponent } from '../../shared/data-table/data-table.component';
import { IstDatePipe } from '../../shared/pipes/ist-date.pipe';
import { ApplicationRow, JobApplicationsList, PostedJobsApiService } from '../posted-jobs/posted-jobs-api.service';

const SOURCE_FILTERS = ['All', 'Career Website', 'LinkedIn', 'Naukri.com'] as const;

@Component({
  selector: 'app-applications-list',
  standalone: true,
  imports: [CommonModule, RouterLink, DataTableComponent],
  template: `
    <div class="flex flex-col gap-4">
      <div class="panel p-4 flex flex-wrap items-center justify-between gap-4">
        <div>
          @if (data(); as d) {
            <div class="text-[16px] font-bold text-[var(--navy)]">{{ d.jobCode }} — {{ d.jobTitle }}</div>
          } @else {
            <div class="text-[16px] font-bold text-[var(--navy)]">Applications</div>
          }
        </div>

        <div class="flex flex-wrap items-center gap-2">
          @for (src of sourceFilters; track src) {
            <button
              type="button"
              class="btn !h-9 !px-3.5 text-[13px]"
              [class.btn-brand]="activeSource() === src"
              [class.btn-neutral]="activeSource() !== src"
              (click)="selectSource(src)"
            >
              {{ src }}
            </button>
          }
          <a routerLink="/posted-jobs" class="btn btn-neutral !h-9 ml-2">Back to Posted Jobs</a>
        </div>
      </div>

      <app-data-table
        [columns]="columns"
        [rows]="data()?.items ?? []"
        [loading]="loading()"
        [error]="error()"
        emptyMessage="No applications received for this filter."
        exportFileName="applications.csv"
        (retry)="load()"
      >
        <ng-template #rowActions let-row>
          <a
            [routerLink]="['/applications', row.id]"
            class="btn btn-primary !h-8 !px-2.5 !text-[12px]"
          >
            View Candidate Details
          </a>
        </ng-template>
      </app-data-table>
    </div>
  `,
})
export class ApplicationsListComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PostedJobsApiService);
  private readonly datePipe = new IstDatePipe();

  readonly sourceFilters = SOURCE_FILTERS;
  readonly activeSource = signal<string>('All');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly data = signal<JobApplicationsList | null>(null);

  private jobId = 0;

  readonly columns: DataTableColumn<ApplicationRow>[] = [
    { key: 'applicationCode', label: 'REFERENCE', isCode: true, width: '140px' },
    { key: 'fullName', label: 'NAME', width: '160px' },
    { key: 'email', label: 'EMAIL', width: '190px' },
    {
      key: 'totalExperienceYears',
      label: 'EXPERIENCE',
      width: '110px',
      formatter: (r) => `${r.totalExperienceYears} yrs`,
    },
    { key: 'skills', label: 'SKILLS', width: '180px' },
    { key: 'sourceLabel', label: 'SOURCE', width: '130px' },
    {
      key: 'createdAt',
      label: 'APPLIED ON',
      width: '120px',
      formatter: (r) => this.datePipe.transform(r.createdAt),
    },
    { key: 'status', label: 'STATUS', width: '130px' },
  ];

  ngOnInit(): void {
    this.jobId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  selectSource(source: string): void {
    this.activeSource.set(source);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listJobApplications(this.jobId, this.activeSource()).subscribe({
      next: (res) => {
        this.data.set(res);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
