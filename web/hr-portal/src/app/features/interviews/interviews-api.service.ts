import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export type InterviewMode = 'Offline' | 'Online';

export interface GoogleConnectionStatus {
  oauthConfigured: boolean;
  connected: boolean;
  accountEmail: string | null;
  connectedAt: string | null;
}

export interface GoogleConnectUrl {
  authorizationUrl: string;
}

export interface ScheduleInterviewPayload {
  applicationIds: number[];
  mode: InterviewMode;
  interviewDate: string;
  startTimeIst: string;
  endTimeIst: string;
  address: string | null;
  meetingLink: string | null;
  subject: string;
  bodyHtml: string;
}

export interface PreviewInterviewPayload {
  applicationId: number;
  mode: InterviewMode;
  interviewDate: string;
  startTimeIst: string;
  endTimeIst: string;
  address: string | null;
  meetingLink: string | null;
  subject: string;
  bodyHtml: string;
}

export interface ScheduleInterviewResult {
  interviewId: number;
  jobId: number;
  mode: InterviewMode;
  startsAtUtc: string;
  endsAtUtc: string;
  address: string | null;
  meetingLink: string | null;
  googleEventId: string | null;
  emailsQueued: number;
}

export interface InterviewScheduleCandidate {
  applicationId: number;
  applicationCode: string;
  fullName: string;
  email: string;
  status: string;
}

export interface InterviewScheduleItem {
  id: number;
  jobId: number;
  jobCode: string;
  jobTitle: string;
  mode: InterviewMode;
  startsAtUtc: string;
  endsAtUtc: string;
  dateIst: string;
  timeIst: string;
  address: string | null;
  meetingLink: string | null;
  candidates: InterviewScheduleCandidate[];
}

@Injectable({ providedIn: 'root' })
export class InterviewsApiService {
  private readonly http = inject(HttpClient);

  getGoogleStatus() {
    return this.http.get<GoogleConnectionStatus>('/api/v1/admin/settings/google');
  }

  getGoogleConnectUrl() {
    return this.http.get<GoogleConnectUrl>('/api/v1/admin/settings/google/connect');
  }

  disconnectGoogle() {
    return this.http.delete<void>('/api/v1/admin/settings/google');
  }

  previewInterviewEmail(jobId: number, payload: PreviewInterviewPayload) {
    return this.http.post<{ subject: string; bodyHtml: string }>(
      `/api/v1/admin/jobs/${jobId}/interviews/preview`,
      payload,
    );
  }

  scheduleInterview(jobId: number, payload: ScheduleInterviewPayload) {
    return this.http.post<ScheduleInterviewResult>(
      `/api/v1/admin/jobs/${jobId}/interviews`,
      payload,
    );
  }

  listSchedule() {
    return this.http.get<InterviewScheduleItem[]>('/api/v1/admin/interviews');
  }
}
