import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { PostedJobsApiService, ShortlistedCandidate } from '../posted-jobs/posted-jobs-api.service';

@Component({
  selector: 'app-shortlisted-candidates',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <div class="flex flex-col gap-4">
      <div class="flex justify-end">
        <a routerLink="/posted-jobs" class="btn btn-neutral">Back to Posted Jobs</a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading shortlisted candidates...</div>
      } @else if (error(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <!-- Split screen: table left, action panel right -->
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div class="lg:col-span-2 panel overflow-x-auto">
            <table class="w-full border-collapse">
              <thead>
                <tr class="h-[44px] border-b border-[var(--line-strong)] bg-white text-left text-[12px] uppercase tracking-wider">
                  <th class="px-3 w-10">
                    <input
                      type="checkbox"
                      aria-label="Select all shortlisted candidates"
                      [checked]="allSelected()"
                      (change)="toggleAll()"
                    />
                  </th>
                  <th class="px-3">NAME</th>
                  <th class="px-3">EMAIL</th>
                  <th class="px-3">EXPERIENCE</th>
                </tr>
              </thead>
              <tbody>
                @for (c of candidates(); track c.id) {
                  <tr class="h-[48px] border-b border-[var(--row-sep)] hover:bg-[var(--row-hover)]">
                    <td class="px-3">
                      <input
                        type="checkbox"
                        [attr.aria-label]="'Select ' + c.fullName"
                        [checked]="selectedIds().has(c.id)"
                        (change)="toggleRow(c.id)"
                      />
                    </td>
                    <td class="px-3 font-medium">{{ c.fullName }}</td>
                    <td class="px-3">{{ c.email }}</td>
                    <td class="px-3">{{ c.totalExperienceYears }} yrs</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="4" class="px-4 py-8 text-center text-[var(--muted)]">
                      No shortlisted candidates yet. Shortlist applicants from Candidate Details.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="panel p-5 flex flex-col gap-4 h-fit">
            <h2 class="m-0 text-[16px] font-bold text-[var(--navy)]">Shortlisted Actions</h2>
            <p class="m-0 text-[13px] text-[var(--muted)]">
              Selected: <strong>{{ selectedIds().size }}</strong> of {{ candidates().length }} candidate(s).
            </p>

            <button
              type="button"
              class="btn btn-primary w-full"
              [disabled]="selectedIds().size === 0"
              (click)="goToComposeEmail()"
            >
              Send Email
            </button>

            <button
              type="button"
              class="btn btn-secondary w-full"
              [disabled]="selectedIds().size === 0"
              (click)="goToInterviewEmail()"
            >
              Interview Email
            </button>
          </div>
        </div>
      }
    </div>
  `,
})
export class ShortlistedCandidatesComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(PostedJobsApiService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly candidates = signal<ShortlistedCandidate[]>([]);
  readonly selectedIds = signal<Set<number>>(new Set());

  private jobId = 0;

  readonly allSelected = computed(
    () => this.candidates().length > 0 && this.selectedIds().size === this.candidates().length,
  );

  ngOnInit(): void {
    this.jobId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.listShortlisted(this.jobId).subscribe({
      next: (rows) => {
        this.candidates.set(rows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  toggleAll(): void {
    if (this.allSelected()) {
      this.selectedIds.set(new Set());
    } else {
      this.selectedIds.set(new Set(this.candidates().map((c) => c.id)));
    }
  }

  toggleRow(id: number): void {
    this.selectedIds.update((set) => {
      const next = new Set(set);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  }

  goToComposeEmail(): void {
    const ids = Array.from(this.selectedIds()).join(',');
    void this.router.navigate(['/posted-jobs', this.jobId, 'shortlisted', 'email'], {
      queryParams: { ids },
    });
  }

  goToInterviewEmail(): void {
    const ids = Array.from(this.selectedIds()).join(',');
    void this.router.navigate(['/posted-jobs', this.jobId, 'shortlisted', 'interview'], {
      queryParams: { ids },
    });
  }
}
