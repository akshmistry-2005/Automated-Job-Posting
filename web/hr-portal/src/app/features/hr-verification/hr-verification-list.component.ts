import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { DataTableColumn, DataTableComponent } from '../../shared/data-table/data-table.component';
import {
  EvaluationAndOnboardingApiService,
  OnboardingCaseListItem,
} from '../evaluation/evaluation-onboarding-api.service';

@Component({
  selector: 'app-hr-verification-list',
  standalone: true,
  imports: [CommonModule, RouterLink, DataTableComponent],
  template: `
    <div class="flex flex-col gap-4">
      <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">HR Verification &amp; Onboarding</h1>

      <app-data-table
        [columns]="columns"
        [rows]="cases()"
        [loading]="loading()"
        [error]="error()"
        emptyMessage="No onboarding cases yet. Hire a candidate from Interview Evaluation."
        exportFileName="onboarding-cases.csv"
        (retry)="load()"
      >
        <ng-template #rowActions let-row>
          <a
            [routerLink]="['/hr-verification', row.id]"
            class="text-[var(--link)] text-[13px] font-semibold"
          >
            Verify
          </a>
        </ng-template>
      </app-data-table>
    </div>
  `,
})
export class HrVerificationListComponent implements OnInit {
  private readonly api = inject(EvaluationAndOnboardingApiService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly cases = signal<OnboardingCaseListItem[]>([]);

  readonly columns: DataTableColumn<OnboardingCaseListItem>[] = [
    { key: 'jobCode', label: 'JOB ID', isCode: true },
    { key: 'candidateName', label: 'CANDIDATE' },
    { key: 'jobTitle', label: 'JOB TITLE' },
    {
      key: 'joiningDate',
      label: 'JOINING DATE',
      formatter: (row) => {
        const parts = row.joiningDate.split('-');
        return parts.length === 3 ? `${parts[2]}-${parts[1]}-${parts[0]}` : row.joiningDate;
      },
    },
    {
      key: 'verifiedCount',
      label: 'PROGRESS',
      formatter: (row) => `${row.verifiedCount} of ${row.totalDocuments}`,
    },
    { key: 'status', label: 'STATUS' },
  ];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listOnboardingCases().subscribe({
      next: (rows) => {
        this.cases.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
