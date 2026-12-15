import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { IstDatePipe, IstTimePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import {
  EvaluationAndOnboardingApiService,
  OnboardingCaseDetail,
  OnboardingDocStatus,
  OnboardingDocType,
  OnboardingDocument,
} from '../evaluation/evaluation-onboarding-api.service';

const DOC_LABELS: Record<OnboardingDocType, string> = {
  ID_PROOF: 'ID Proof',
  EDUCATION: 'Education Certificates',
  PREV_EMPLOYMENT: 'Previous Employment Letter',
};

@Component({
  selector: 'app-hr-verification-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, IstDatePipe, IstTimePipe],
  template: `
    <div class="flex flex-col gap-5">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">Onboarding Document Verification</h1>
        <a routerLink="/hr-verification" class="btn btn-neutral">Back to HR Verification</a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading onboarding case...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else if (detail(); as d) {
        <div class="panel p-5 flex flex-wrap items-center justify-between gap-4">
          <div class="flex flex-col gap-1 text-[14px]">
            <div class="font-bold text-[18px] text-[var(--navy)]">
              {{ d.candidateName }} ({{ d.applicationCode }})
            </div>
            <div class="text-[var(--muted)]">
              {{ d.jobCode }} — {{ d.jobTitle }} · Joining Date: <strong>{{ formatJoiningDate(d.joiningDate) }}</strong>
            </div>
            <div class="text-[13px]">
              Progress: <strong>{{ verifiedCount() }} of {{ d.documents.length }}</strong>
            </div>
          </div>

          <div class="flex items-center gap-3">
            <span
              class="px-3 py-1 rounded-[4px] text-[12px] font-bold text-white"
              [class.bg-[var(--success)]]="d.status === 'Completed'"
              [class.bg-[var(--muted)]]="d.status !== 'Completed'"
            >
              {{ d.status }}
            </span>

            <button
              type="button"
              class="btn btn-primary"
              [disabled]="!d.canComplete || d.status === 'Completed' || completing()"
              (click)="completeCase()"
            >
              {{ completing() ? 'Completing...' : 'Mark Onboarding Complete' }}
            </button>
          </div>
        </div>

        <div class="flex flex-col gap-4">
          @for (doc of d.documents; track doc.docType) {
            <div class="panel p-5 flex flex-col gap-3">
              <div class="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <h2 class="m-0 text-[16px] font-bold text-[var(--navy)]">{{ labelFor(doc.docType) }}</h2>
                  @if (doc.verifiedBy && doc.verifiedAt) {
                    <div class="text-[12px] text-[var(--muted)]">
                      Verified by {{ doc.verifiedBy }} on {{ doc.verifiedAt | istDate }} {{ doc.verifiedAt | istTime }}
                    </div>
                  }
                </div>

                <span
                  class="px-2.5 py-0.5 rounded-[4px] text-[12px] font-bold"
                  [class.bg-emerald-50]="doc.status === 'Verified' || doc.status === 'NotApplicable'"
                  [class.text-emerald-700]="doc.status === 'Verified' || doc.status === 'NotApplicable'"
                  [class.bg-red-50]="doc.status === 'Rejected'"
                  [class.text-red-700]="doc.status === 'Rejected'"
                  [class.bg-slate-100]="doc.status === 'Pending'"
                >
                  {{ doc.status }}
                </span>
              </div>

              <!-- Uploaded files -->
              <div class="flex flex-wrap items-center justify-between gap-3 border-t border-[var(--line)] pt-3">
                <div class="flex flex-wrap gap-2">
                  @for (f of doc.files; track f.fileId) {
                    <a
                      [href]="fileUrl(f.fileId)"
                      target="_blank"
                      rel="noopener noreferrer"
                      class="px-2.5 py-1 rounded-[4px] border border-[var(--line)] bg-[var(--head)] text-[12px] text-[var(--link)] no-underline"
                    >
                      {{ f.originalName }}
                    </a>
                  } @empty {
                    <span class="text-[13px] text-[var(--muted)]">No files uploaded yet (PDF, PNG, JPEG, max 5 files).</span>
                  }
                </div>

                @if (d.status !== 'Completed') {
                  <label class="btn btn-neutral cursor-pointer text-[12px]">
                    Upload File ({{ doc.files.length }}/5)
                    <input
                      type="file"
                      class="hidden"
                      accept=".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg"
                      [disabled]="doc.files.length >= 5"
                      (change)="onFileSelected(doc.docType, $event)"
                    />
                  </label>
                }
              </div>

              <!-- Verification controls -->
              @if (d.status !== 'Completed') {
                <div class="flex flex-wrap items-center justify-between gap-3 border-t border-[var(--line)] pt-3">
                  <input
                    type="text"
                    class="form-input !w-72 !h-9 text-[13px]"
                    [attr.aria-label]="'Remark for ' + labelFor(doc.docType)"
                    placeholder="Remark (required when rejecting)"
                    [(ngModel)]="remarks[doc.docType]"
                  />

                  <div class="flex gap-2">
                    <button
                      type="button"
                      class="btn btn-primary !h-9 text-[12px]"
                      (click)="setDocStatus(doc.docType, 'Verified')"
                    >
                      Verify
                    </button>
                    <button
                      type="button"
                      class="btn btn-neutral !h-9 text-[12px]"
                      (click)="setDocStatus(doc.docType, 'NotApplicable')"
                    >
                      Not Applicable
                    </button>
                    <button
                      type="button"
                      class="btn btn-danger !h-9 text-[12px]"
                      (click)="setDocStatus(doc.docType, 'Rejected')"
                    >
                      Reject
                    </button>
                  </div>
                </div>
              } @else if (doc.remark) {
                <div class="text-[13px] text-[var(--muted)]">Remark: {{ doc.remark }}</div>
              }
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class HrVerificationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(EvaluationAndOnboardingApiService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly detail = signal<OnboardingCaseDetail | null>(null);
  readonly completing = signal(false);
  readonly remarks: Partial<Record<OnboardingDocType, string>> = {};

  private caseId = 0;

  readonly verifiedCount = computed(() => {
    const docs = this.detail()?.documents ?? [];
    return docs.filter((d) => d.status === 'Verified' || d.status === 'NotApplicable').length;
  });

  ngOnInit(): void {
    this.caseId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.api.getOnboardingCase(this.caseId).subscribe({
      next: (d) => {
        this.detail.set(d);
        for (const doc of d.documents) {
          this.remarks[doc.docType] = doc.remark ?? '';
        }
        this.loading.set(false);
      },
      error: (err) => {
        this.loadError.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  labelFor(type: OnboardingDocType): string {
    return DOC_LABELS[type] ?? type;
  }

  formatJoiningDate(dateStr: string): string {
    const parts = dateStr.split('-');
    return parts.length === 3 ? `${parts[2]}-${parts[1]}-${parts[0]}` : dateStr;
  }

  fileUrl(fileId: number): string {
    return this.api.onboardingFileUrl(this.caseId, fileId);
  }

  onFileSelected(docType: OnboardingDocType, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.api.uploadOnboardingFile(this.caseId, docType, file).subscribe({
      next: () => {
        input.value = '';
        this.toast.success('Document file uploaded.');
        this.load();
      },
      error: (err) => {
        input.value = '';
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  setDocStatus(docType: OnboardingDocType, status: OnboardingDocStatus): void {
    const remark = this.remarks[docType] ?? null;
    if (status === 'Rejected' && !remark?.trim()) {
      this.toast.error('Remark is required when rejecting a document.');
      return;
    }

    this.api.updateDocumentStatus(this.caseId, docType, status, remark).subscribe({
      next: (_updated: OnboardingDocument) => {
        this.toast.success(`${this.labelFor(docType)} marked ${status}.`);
        this.load();
      },
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }

  completeCase(): void {
    this.completing.set(true);
    this.api.completeOnboardingCase(this.caseId).subscribe({
      next: (updated) => {
        this.detail.set(updated);
        this.completing.set(false);
        this.toast.success('Onboarding marked Completed.');
      },
      error: (err) => {
        this.completing.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
