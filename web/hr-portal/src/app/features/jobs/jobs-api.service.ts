import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export type JobStatus = 'DRAFT' | 'OPEN' | 'CLOSED';
export type JobPlatform = 'CAREER_PAGE' | 'LINKEDIN' | 'NAUKRI';

export interface NextJobIdResponse {
  jobCode: string;
}

export interface JobSummaryAdmin {
  id: number;
  jobCode: string;
  postingDate: string;
  title: string;
  department: string;
  designation: string;
  location: string;
  yearsOfExperience: string;
  vacancies: number;
  platforms: JobPlatform[];
  status: JobStatus;
}

export interface JobDetailAdmin {
  id: number;
  jobCode: string;
  postingDate: string;
  title: string;
  department: string;
  designation: string;
  location: string;
  yearsOfExperience: string;
  vacancies: number;
  skills: string[];
  descriptionHtml: string;
  descriptionText: string;
  platforms: JobPlatform[];
  status: JobStatus;
  confirmedAt: string | null;
  closedAt: string | null;
  updatedAt: string;
}

export interface CreateOrUpdateJobPayload {
  postingDate: string;
  title: string;
  department: string;
  designation: string;
  location: string;
  yearsOfExperience: string;
  vacancies: number;
  skills: string[];
  descriptionHtml: string;
  platforms: JobPlatform[];
}

@Injectable({ providedIn: 'root' })
export class JobsApiService {
  private readonly http = inject(HttpClient);

  getNextJobId() {
    return this.http.get<NextJobIdResponse>('/api/v1/admin/jobs/next-id');
  }

  listJobs() {
    return this.http.get<JobSummaryAdmin[]>('/api/v1/admin/jobs');
  }

  getJob(id: number) {
    return this.http.get<JobDetailAdmin>(`/api/v1/admin/jobs/${id}`);
  }

  getPreview(id: number) {
    return this.http.get<JobDetailAdmin>(`/api/v1/admin/jobs/${id}/preview`);
  }

  createDraft(payload: CreateOrUpdateJobPayload) {
    return this.http.post<JobDetailAdmin>('/api/v1/admin/jobs', payload);
  }

  updateJob(id: number, payload: CreateOrUpdateJobPayload) {
    return this.http.put<JobDetailAdmin>(`/api/v1/admin/jobs/${id}`, payload);
  }

  confirmJob(id: number) {
    return this.http.post<JobDetailAdmin>(`/api/v1/admin/jobs/${id}/confirm`, null);
  }

  closeJob(id: number) {
    return this.http.post<JobDetailAdmin>(`/api/v1/admin/jobs/${id}/close`, null);
  }
}
