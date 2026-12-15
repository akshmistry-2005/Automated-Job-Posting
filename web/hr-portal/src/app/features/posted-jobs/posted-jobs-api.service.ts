import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { JobPlatform, JobStatus } from '../jobs/jobs-api.service';

export type ApplicationStatus = 'Applied' | 'Shortlisted' | 'InterviewScheduled' | 'Hired' | 'Rejected';

export interface PostedJobCard {
  id: number;
  jobCode: string;
  status: JobStatus;
  title: string;
  descriptionHtml: string;
  location: string;
  platforms: JobPlatform[];
  postingDate: string;
  vacancies: number;
  totalApplications: number;
  shortlistedCount: number;
}

export interface ApplicationRow {
  id: number;
  applicationCode: string;
  fullName: string;
  email: string;
  totalExperienceYears: number;
  skills: string;
  sourceLabel: string;
  createdAt: string;
  status: ApplicationStatus;
}

export interface JobApplicationsList {
  jobId: number;
  jobCode: string;
  jobTitle: string;
  jobStatus: JobStatus;
  items: ApplicationRow[];
}

export interface StatusHistoryItem {
  fromStatus: ApplicationStatus | null;
  toStatus: ApplicationStatus;
  note: string | null;
  changedBy: string;
  changedAt: string;
}

export interface CandidateDetail {
  id: number;
  jobId: number;
  jobCode: string;
  jobTitle: string;
  applicationCode: string;
  fullName: string;
  email: string;
  totalExperienceYears: number;
  skills: string;
  sourceLabel: string;
  utmSource: string | null;
  utmMedium: string | null;
  utmCampaign: string | null;
  consentAcceptedAt: string;
  createdAt: string;
  status: ApplicationStatus;
  resumeFileName: string;
  coverLetterFileName: string;
  history: StatusHistoryItem[];
}

export interface ShortlistedCandidate {
  id: number;
  applicationCode: string;
  fullName: string;
  email: string;
  totalExperienceYears: number;
  skills: string;
  status: ApplicationStatus;
}

@Injectable({ providedIn: 'root' })
export class PostedJobsApiService {
  private readonly http = inject(HttpClient);

  listPostedJobs() {
    return this.http.get<PostedJobCard[]>('/api/v1/admin/posted-jobs');
  }

  listJobApplications(jobId: number, source?: string) {
    let params = new HttpParams();
    if (source && source !== 'All') {
      params = params.set('source', source);
    }
    return this.http.get<JobApplicationsList>(`/api/v1/admin/jobs/${jobId}/applications`, { params });
  }

  listShortlisted(jobId: number) {
    return this.http.get<ShortlistedCandidate[]>(`/api/v1/admin/jobs/${jobId}/shortlisted`);
  }

  getCandidateDetails(id: number) {
    return this.http.get<CandidateDetail>(`/api/v1/admin/applications/${id}`);
  }

  resumeUrl(id: number): string {
    return `${environment.apiBaseUrl}/api/v1/admin/applications/${id}/resume`;
  }

  coverLetterUrl(id: number): string {
    return `${environment.apiBaseUrl}/api/v1/admin/applications/${id}/cover-letter`;
  }

  shortlist(id: number) {
    return this.http.post<CandidateDetail>(`/api/v1/admin/applications/${id}/shortlist`, null);
  }

  reject(id: number, note?: string) {
    return this.http.post<CandidateDetail>(`/api/v1/admin/applications/${id}/reject`, { note: note ?? null });
  }

  deleteApplication(id: number) {
    return this.http.delete<void>(`/api/v1/admin/applications/${id}`);
  }
}
