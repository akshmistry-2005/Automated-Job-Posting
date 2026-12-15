import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { ToastService } from '../../shared/toast/toast.service';
import { CreateOrUpdateJobPayload, JobPlatform, JobsApiService } from './jobs-api.service';

function todayIsoInIst(): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Kolkata',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date());
  const year = parts.find((p) => p.type === 'year')?.value ?? '2026';
  const month = parts.find((p) => p.type === 'month')?.value ?? '12';
  const day = parts.find((p) => p.type === 'day')?.value ?? '04';
  return `${year}-${month}-${day}`;
}

@Component({
  selector: 'app-post-job',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <div class="panel p-6 max-w-5xl">
      <div class="flex items-center justify-between border-b border-[var(--line)] pb-4 mb-6">
        <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">
          {{ editJobId() ? 'Edit Job Posting' : 'Post a Job' }}
        </h2>
        <a routerLink="/jobs" class="btn btn-neutral">Back to Jobs</a>
      </div>

      @if (loading()) {
        <div class="py-8 text-[var(--muted)]">Loading job form...</div>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-5" novalidate>
          <!-- Two-column grid -->
          <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label for="job-id" class="block text-[13px] font-semibold mb-1">Job ID</label>
              <input id="job-id" type="text" class="form-input font-bold text-[var(--navy)]" [value]="jobCode()" readonly />
            </div>

            <div>
              <label for="posting-date" class="block text-[13px] font-semibold mb-1">Posting Date</label>
              <input id="posting-date" type="date" class="form-input" formControlName="postingDate" />
              @if (showError('postingDate')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Posting date is required.</div>
              }
            </div>

            <div>
              <label for="job-title" class="block text-[13px] font-semibold mb-1">Job Title</label>
              <input id="job-title" type="text" class="form-input" formControlName="title" />
              @if (showError('title')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Title is required.</div>
              }
            </div>

            <div>
              <label for="job-department" class="block text-[13px] font-semibold mb-1">Department</label>
              <input id="job-department" type="text" class="form-input" formControlName="department" />
              @if (showError('department')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Department is required.</div>
              }
            </div>

            <div>
              <label for="job-designation" class="block text-[13px] font-semibold mb-1">Designation</label>
              <input id="job-designation" type="text" class="form-input" formControlName="designation" />
              @if (showError('designation')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Designation is required.</div>
              }
            </div>

            <div>
              <label for="job-location" class="block text-[13px] font-semibold mb-1">Location</label>
              <input id="job-location" type="text" class="form-input" formControlName="location" />
              @if (showError('location')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Location is required.</div>
              }
            </div>

            <div>
              <label for="job-exp" class="block text-[13px] font-semibold mb-1">Years of Experience</label>
              <input id="job-exp" type="text" class="form-input" formControlName="yearsOfExperience" placeholder="e.g. 3-5 years" />
              @if (showError('yearsOfExperience')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Years of experience is required.</div>
              }
            </div>

            <div>
              <label for="job-vacancies" class="block text-[13px] font-semibold mb-1">Number of Vacancies</label>
              <input id="job-vacancies" type="number" min="1" class="form-input" formControlName="vacancies" />
              @if (showError('vacancies')) {
                <div class="text-[12px] text-[var(--danger)] mt-1">Vacancies must be at least 1.</div>
              }
            </div>
          </div>

          <div>
            <label for="job-skills" class="block text-[13px] font-semibold mb-1">Skills (comma-separated)</label>
            <input id="job-skills" type="text" class="form-input" formControlName="skillsText" placeholder=".NET, MySQL, Angular" />
            @if (showError('skillsText')) {
              <div class="text-[12px] text-[var(--danger)] mt-1">At least one skill is required.</div>
            }
          </div>

          <div>
            <div class="flex items-center justify-between mb-1">
              <label for="job-description" class="block text-[13px] font-semibold">Job Description HTML</label>
              <div class="flex gap-1">
                <button type="button" class="btn btn-neutral !h-7 !px-2 text-[12px]" (click)="insertTag('strong')">Bold</button>
                <button type="button" class="btn btn-neutral !h-7 !px-2 text-[12px]" (click)="insertTag('ul')">List</button>
                <button type="button" class="btn btn-neutral !h-7 !px-2 text-[12px]" (click)="insertTag('p')">Paragraph</button>
              </div>
            </div>
            <textarea
              id="job-description"
              rows="6"
              class="w-full p-3 border border-[var(--line)] rounded-[2px] text-[14px] font-sans"
              formControlName="descriptionHtml"
              placeholder="<p>Describe responsibilities, requirements, and perks...</p>"
            ></textarea>
            @if (showError('descriptionHtml')) {
              <div class="text-[12px] text-[var(--danger)] mt-1">Job description is required.</div>
            }
          </div>

          <div>
            <div class="text-[13px] font-semibold mb-2">Platforms (at least one)</div>
            <div class="flex flex-wrap gap-6">
              @for (p of platformOptions; track p.value) {
                <label class="inline-flex items-center gap-2 cursor-pointer">
                  <input
                    type="checkbox"
                    [checked]="selectedPlatforms().has(p.value)"
                    (change)="togglePlatform(p.value)"
                  />
                  <span>{{ p.label }}</span>
                </label>
              }
            </div>
            @if (submitted() && selectedPlatforms().size === 0) {
              <div class="text-[12px] text-[var(--danger)] mt-1">Select at least one posting platform.</div>
            }
          </div>

          <div class="flex justify-end gap-3 pt-4 border-t border-[var(--line)]">
            <a routerLink="/jobs" class="btn btn-neutral">Cancel</a>
            <button type="submit" class="btn btn-primary" [disabled]="saving()">
              {{ saving() ? 'Saving...' : (editJobId() ? 'Save and Preview' : 'Save and Preview') }}
            </button>
          </div>
        </form>
      }
    </div>
  `,
})
export class PostJobComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly jobsApi = inject(JobsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  readonly platformOptions: { value: JobPlatform; label: string }[] = [
    { value: 'CAREER_PAGE', label: 'Career Page' },
    { value: 'LINKEDIN', label: 'LinkedIn' },
    { value: 'NAUKRI', label: 'Naukri.com' },
  ];

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly submitted = signal(false);
  readonly editJobId = signal<number | null>(null);
  readonly jobCode = signal('');
  readonly selectedPlatforms = signal<Set<JobPlatform>>(new Set(['CAREER_PAGE']));

  readonly form = this.fb.nonNullable.group({
    postingDate: [todayIsoInIst(), [Validators.required]],
    title: ['', [Validators.required]],
    department: ['', [Validators.required]],
    designation: ['', [Validators.required]],
    location: ['', [Validators.required]],
    yearsOfExperience: ['', [Validators.required]],
    vacancies: [1, [Validators.required, Validators.min(1)]],
    skillsText: ['', [Validators.required]],
    descriptionHtml: ['', [Validators.required]],
  });

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam) {
      const id = Number(idParam);
      this.editJobId.set(id);
      this.jobsApi.getJob(id).subscribe({
        next: (job) => {
          this.jobCode.set(job.jobCode);
          this.form.patchValue({
            postingDate: job.postingDate,
            title: job.title,
            department: job.department,
            designation: job.designation,
            location: job.location,
            yearsOfExperience: job.yearsOfExperience,
            vacancies: job.vacancies,
            skillsText: job.skills.join(', '),
            descriptionHtml: job.descriptionHtml,
          });
          this.selectedPlatforms.set(new Set(job.platforms));
          this.loading.set(false);
        },
        error: (err) => {
          this.toast.error(extractApiError(err).message);
          this.loading.set(false);
        },
      });
    } else {
      this.jobsApi.getNextJobId().subscribe({
        next: (res) => {
          this.jobCode.set(res.jobCode);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
        },
      });
    }
  }

  showError(controlName: keyof typeof this.form.controls): boolean {
    const ctrl = this.form.controls[controlName];
    return ctrl.invalid && (ctrl.touched || this.submitted());
  }

  togglePlatform(platform: JobPlatform): void {
    this.selectedPlatforms.update((set) => {
      const next = new Set(set);
      if (next.has(platform)) {
        next.delete(platform);
      } else {
        next.add(platform);
      }
      return next;
    });
  }

  insertTag(tag: 'strong' | 'ul' | 'p'): void {
    const current = this.form.controls.descriptionHtml.value;
    const snippet =
      tag === 'ul'
        ? '\n<ul>\n  <li>Requirement</li>\n</ul>'
        : tag === 'strong'
          ? '<strong>Bold text</strong>'
          : '<p>Paragraph</p>';
    this.form.controls.descriptionHtml.setValue(`${current}${snippet}`);
  }

  submit(): void {
    this.submitted.set(true);
    if (this.form.invalid || this.selectedPlatforms().size === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const skills = raw.skillsText
      .split(',')
      .map((s) => s.trim())
      .filter((s) => s.length > 0);

    if (skills.length === 0) {
      this.toast.error('Enter at least one skill.');
      return;
    }

    const payload: CreateOrUpdateJobPayload = {
      postingDate: raw.postingDate,
      title: raw.title,
      department: raw.department,
      designation: raw.designation,
      location: raw.location,
      yearsOfExperience: raw.yearsOfExperience,
      vacancies: raw.vacancies,
      skills,
      descriptionHtml: raw.descriptionHtml,
      platforms: Array.from(this.selectedPlatforms()),
    };

    this.saving.set(true);
    const id = this.editJobId();
    const request$ = id ? this.jobsApi.updateJob(id, payload) : this.jobsApi.createDraft(payload);

    request$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        void this.router.navigate(['/jobs', saved.id, 'preview']);
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
