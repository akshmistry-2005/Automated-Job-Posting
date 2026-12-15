import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IstDatePipe } from '../pipes/ist-date.pipe';

export interface JobCardModel {
  id: number;
  jobCode: string;
  status: 'OPEN' | 'CLOSED' | 'DRAFT';
  title: string;
  location: string;
  platformsLabel: string;
  postingDate: string;
  vacancies: number;
  shortlistedCount?: number;
  totalApplications?: number;
}

@Component({
  selector: 'app-job-card',
  standalone: true,
  imports: [CommonModule, RouterLink, IstDatePipe],
  styles: [
    `
      .job-card {
        background: #ffffff;
        border: 1px solid #e6e8ec;
        border-radius: 6px;
        padding: 20px;
        box-shadow: 0 1px 3px rgba(16, 24, 40, 0.08);
        transition: box-shadow 150ms ease;
      }

      .job-card:hover {
        box-shadow: 0 4px 10px rgba(16, 24, 40, 0.12);
      }
    `,
  ],
  template: `
    <article class="job-card flex flex-col justify-between gap-4">
      <div>
        <!-- Header: Job ID bold navy left, status badge right -->
        <div class="flex items-center justify-between gap-2 pb-3 mb-3 border-b border-[var(--row-sep)]">
          <span class="text-[18px] font-bold text-[var(--navy)]">{{ job.jobCode }}</span>
          <span
            class="badge"
            [class.badge-success]="job.status === 'OPEN'"
            [class.badge-neutral]="job.status !== 'OPEN'"
          >
            {{ job.status }}
          </span>
        </div>

        <!-- Body lines -->
        <div class="flex flex-col gap-1.5 text-[14px] text-[var(--ink)]">
          <div><strong class="font-semibold">Job Title:</strong> {{ job.title }}</div>
          <div>
            <strong class="font-semibold">Description:</strong>
            <button
              type="button"
              class="ml-1 bg-transparent border-0 p-0 text-[var(--link)] underline cursor-pointer font-medium"
              (click)="viewJd.emit()"
            >
              View JD
            </button>
          </div>
          <div><strong class="font-semibold">Location:</strong> {{ job.location }}</div>
          <div><strong class="font-semibold">Posted Platforms:</strong> {{ job.platformsLabel }}</div>
          <div><strong class="font-semibold">Posted Date:</strong> {{ job.postingDate | istDate }}</div>
          <div><strong class="font-semibold">Number of Positions:</strong> {{ job.vacancies }}</div>
        </div>
      </div>

      <!-- Footer -->
      <div class="flex flex-wrap items-center justify-end gap-2 pt-2">
        @if (showDefaultActions) {
          <a
            [routerLink]="['/posted-jobs', job.id, 'shortlisted']"
            class="btn btn-secondary !text-[13px] !px-3"
          >
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
              <circle cx="8.5" cy="7" r="4" />
              <polyline points="17 11 19 13 23 9" />
            </svg>
            View Shortlisted {{ job.shortlistedCount ?? 0 }} Candidates
          </a>

          <a
            [routerLink]="['/posted-jobs', job.id, 'applications']"
            class="btn btn-primary !text-[13px] !px-3"
          >
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
              <circle cx="9" cy="7" r="4" />
              <path d="M23 21v-2a4 4 0 0 0-3-3.87" />
              <path d="M16 3.13a4 4 0 0 1 0 7.75" />
            </svg>
            View {{ job.totalApplications ?? 0 }} Applications
          </a>
        } @else {
          <ng-content />
        }
      </div>
    </article>
  `,
})
export class JobCardComponent {
  @Input({ required: true }) job!: JobCardModel;
  @Input() showDefaultActions = true;
  @Output() viewJd = new EventEmitter<void>();
}
