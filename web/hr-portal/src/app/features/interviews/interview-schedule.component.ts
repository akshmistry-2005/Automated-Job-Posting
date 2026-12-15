import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { DataTableColumn, DataTableComponent } from '../../shared/data-table/data-table.component';
import { InterviewScheduleItem, InterviewsApiService } from './interviews-api.service';

@Component({
  selector: 'app-interview-schedule',
  standalone: true,
  imports: [CommonModule, RouterLink, DataTableComponent],
  template: `
    <div class="flex flex-col gap-4">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Interview Schedule</h1>
        <a routerLink="/posted-jobs" class="btn btn-neutral">Go to Posted Jobs</a>
      </div>

      <app-data-table
        [columns]="columns"
        [rows]="items()"
        [loading]="loading()"
        [error]="error()"
        emptyMessage="No interviews scheduled yet. Schedule interviews from Posted Jobs -> Shortlisted."
        exportFileName="interview-schedule.csv"
        (retry)="load()"
      >
        <ng-template #rowActions let-row>
          @if (row.mode === 'Online' && row.meetingLink) {
            <a
              [href]="row.meetingLink"
              target="_blank"
              rel="noopener noreferrer"
              class="text-[var(--link)] text-[12px] font-semibold"
            >
              Join Meet
            </a>
          } @else {
            <span class="text-[12px] text-[var(--muted)]">In Person</span>
          }
        </ng-template>
      </app-data-table>
    </div>
  `,
})
export class InterviewScheduleComponent implements OnInit {
  private readonly api = inject(InterviewsApiService);

  readonly items = signal<InterviewScheduleItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly columns: DataTableColumn<InterviewScheduleItem>[] = [
    { key: 'jobCode', label: 'JOB CODE', isCode: true },
    { key: 'jobTitle', label: 'JOB TITLE' },
    { key: 'dateIst', label: 'DATE (IST)' },
    { key: 'timeIst', label: 'TIME (IST)' },
    { key: 'mode', label: 'MODE' },
    {
      key: 'candidates',
      label: 'CANDIDATES',
      formatter: (row) => row.candidates.map((c) => c.fullName).join(', '),
    },
    {
      key: 'meetingLink',
      label: 'LINK / ADDRESS',
      formatter: (row) => (row.mode === 'Online' ? (row.meetingLink ?? '') : (row.address ?? '')),
    },
  ];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listSchedule().subscribe({
      next: (rows) => {
        this.items.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
