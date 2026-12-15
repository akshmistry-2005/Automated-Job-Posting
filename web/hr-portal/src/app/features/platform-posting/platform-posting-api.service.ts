import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { JobPlatform, JobStatus } from '../jobs/jobs-api.service';

export type PlatformPostStatus = 'LIVE' | 'READY_TO_POST' | 'POSTED' | 'FAILED';

export interface PlatformPostItem {
  platform: JobPlatform;
  platformLabel: string;
  status: PlatformPostStatus;
  applyUrl: string;
  listingText: string;
  externalUrl: string | null;
  postedAt: string | null;
  lastError?: string | null;
}

export interface JobPlatformPosts {
  jobId: number;
  jobCode: string;
  jobTitle: string;
  jobStatus: JobStatus;
  platforms: PlatformPostItem[];
}

export interface AuditLogItem {
  id: number;
  actor: string;
  action: string;
  entityType: string;
  entityId: string;
  detailsJson: string | null;
  ip: string | null;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class PlatformPostingApiService {
  private readonly http = inject(HttpClient);

  getJobPlatformPosts(jobId: number) {
    return this.http.get<JobPlatformPosts>(`/api/v1/admin/jobs/${jobId}/platform-posts`);
  }

  markAsPosted(jobId: number, platform: JobPlatform, externalUrl: string | null) {
    return this.http.post<PlatformPostItem>(
      `/api/v1/admin/jobs/${jobId}/platform-posts/${platform}/mark-posted`,
      { externalUrl: externalUrl || null },
    );
  }

  listAuditLogs(take = 100) {
    return this.http.get<AuditLogItem[]>(`/api/v1/admin/audit-logs?take=${take}`);
  }
}
