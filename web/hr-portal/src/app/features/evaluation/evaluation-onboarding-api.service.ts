import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { JobStatus } from '../jobs/jobs-api.service';
import { ApplicationStatus } from '../posted-jobs/posted-jobs-api.service';

export interface EvaluationJobCard {
  jobId: number;
  jobCode: string;
  jobTitle: string;
  status: JobStatus;
  vacancies: number;
  interviewScheduledCount: number;
  hiredCount: number;
}

export interface EvaluationCandidate {
  applicationId: number;
  applicationCode: string;
  fullName: string;
  email: string;
  totalExperienceYears: number;
  skills: string;
  status: ApplicationStatus;
  evaluationRating: number | null;
  evaluationNote: string | null;
}

export interface EvaluationJobDetail {
  jobId: number;
  jobCode: string;
  jobTitle: string;
  vacancies: number;
  hiredCount: number;
  vacancyWarning: boolean;
  candidates: EvaluationCandidate[];
}

export interface HirePayload {
  joiningDate: string;
  subject: string;
  bodyHtml: string;
}

export interface HireResult {
  applicationId: number;
  offerId: number;
  onboardingCaseId: number;
  status: ApplicationStatus;
  joiningDate: string;
  vacancyWarning: boolean;
  hiredCount: number;
  vacancies: number;
}

export type OnboardingCaseStatus = 'InProgress' | 'Completed';
export type OnboardingDocType = 'ID_PROOF' | 'EDUCATION' | 'PREV_EMPLOYMENT';
export type OnboardingDocStatus = 'Pending' | 'Verified' | 'Rejected' | 'NotApplicable';

export interface OnboardingCaseListItem {
  id: number;
  applicationId: number;
  applicationCode: string;
  candidateName: string;
  jobCode: string;
  jobTitle: string;
  joiningDate: string;
  verifiedCount: number;
  totalDocuments: number;
  status: OnboardingCaseStatus;
}

export interface OnboardingUploadedFile {
  fileId: number;
  originalName: string;
  mimeType: string;
  sizeBytes: number;
  createdAt: string;
}

export interface OnboardingDocument {
  docType: OnboardingDocType;
  status: OnboardingDocStatus;
  remark: string | null;
  verifiedBy: string | null;
  verifiedAt: string | null;
  files: OnboardingUploadedFile[];
}

export interface OnboardingCaseDetail {
  id: number;
  applicationId: number;
  applicationCode: string;
  candidateName: string;
  candidateEmail: string;
  jobCode: string;
  jobTitle: string;
  joiningDate: string;
  status: OnboardingCaseStatus;
  createdAt: string;
  completedAt: string | null;
  canComplete: boolean;
  documents: OnboardingDocument[];
}

@Injectable({ providedIn: 'root' })
export class EvaluationAndOnboardingApiService {
  private readonly http = inject(HttpClient);

  listEvaluationJobs() {
    return this.http.get<EvaluationJobCard[]>('/api/v1/admin/evaluation/jobs');
  }

  getJobEvaluation(jobId: number) {
    return this.http.get<EvaluationJobDetail>(`/api/v1/admin/jobs/${jobId}/evaluation`);
  }

  saveEvaluationNotes(applicationId: number, rating: number | null, note: string | null) {
    return this.http.put<EvaluationCandidate>(`/api/v1/admin/applications/${applicationId}/evaluation`, {
      rating,
      note,
    });
  }

  previewOffer(applicationId: number, payload: HirePayload) {
    return this.http.post<{ subject: string; bodyHtml: string }>(
      `/api/v1/admin/applications/${applicationId}/hire/preview`,
      payload,
    );
  }

  hire(applicationId: number, payload: HirePayload) {
    return this.http.post<HireResult>(`/api/v1/admin/applications/${applicationId}/hire`, payload);
  }

  listOnboardingCases() {
    return this.http.get<OnboardingCaseListItem[]>('/api/v1/admin/onboarding');
  }

  getOnboardingCase(caseId: number) {
    return this.http.get<OnboardingCaseDetail>(`/api/v1/admin/onboarding/${caseId}`);
  }

  uploadOnboardingFile(caseId: number, docType: OnboardingDocType, file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<OnboardingDocument>(
      `/api/v1/admin/onboarding/${caseId}/documents/${docType}/files`,
      form,
    );
  }

  updateDocumentStatus(caseId: number, docType: OnboardingDocType, status: OnboardingDocStatus, remark: string | null) {
    return this.http.put<OnboardingDocument>(
      `/api/v1/admin/onboarding/${caseId}/documents/${docType}/status`,
      { status, remark },
    );
  }

  onboardingFileUrl(caseId: number, fileId: number): string {
    return `${environment.apiBaseUrl}/api/v1/admin/onboarding/${caseId}/files/${fileId}`;
  }

  completeOnboardingCase(caseId: number) {
    return this.http.post<OnboardingCaseDetail>(`/api/v1/admin/onboarding/${caseId}/complete`, {});
  }
}
