import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { PlaceholderInfo } from '../emails/email-api.service';
import { PlatformPostStatus } from '../platform-posting/platform-posting-api.service';

export interface LinkedInConnectionStatus {
  oauthConfigured: boolean;
  connected: boolean;
  displayName: string | null;
  accountEmail: string | null;
  connectedAt: string | null;
  accessTokenExpiresAt: string | null;
}

export interface LinkedInConnectUrl {
  authorizationUrl: string;
}

export interface LinkedInVisualConfig {
  backgroundStart: string;
  backgroundEnd: string;
  accentColor: string;
  badgeText: string;
  footerText: string;
  showDepartment: boolean;
  showSkills: boolean;
  useCustomSvg: boolean;
}

export interface LinkedInPostTemplate {
  name: string;
  captionTemplate: string;
  imageSvgTemplate: string;
  visualConfig: LinkedInVisualConfig;
  updatedAt: string;
}

export interface UpdateLinkedInTemplatePayload {
  name: string;
  captionTemplate: string;
  imageSvgTemplate: string | null;
  visualConfig: LinkedInVisualConfig;
}

export interface PreviewLinkedInTemplateResult {
  caption: string;
  imageSvg: string;
  imageBase64Png: string;
}

export interface LinkedInPublishJobResult {
  status: PlatformPostStatus;
  externalUrl: string | null;
  lastError: string | null;
  postedAt: string | null;
}

@Injectable({ providedIn: 'root' })
export class LinkedInApiService {
  private readonly http = inject(HttpClient);

  getStatus() {
    return this.http.get<LinkedInConnectionStatus>('/api/v1/admin/settings/linkedin');
  }

  getConnectUrl() {
    return this.http.get<LinkedInConnectUrl>('/api/v1/admin/settings/linkedin/connect');
  }

  disconnect() {
    return this.http.delete<void>('/api/v1/admin/settings/linkedin');
  }

  getPlaceholders() {
    return this.http.get<PlaceholderInfo[]>('/api/v1/admin/linkedin/placeholders');
  }

  getTemplate() {
    return this.http.get<LinkedInPostTemplate>('/api/v1/admin/linkedin/template');
  }

  updateTemplate(payload: UpdateLinkedInTemplatePayload) {
    return this.http.put<LinkedInPostTemplate>('/api/v1/admin/linkedin/template', payload);
  }

  previewTemplate(draft?: UpdateLinkedInTemplatePayload) {
    return this.http.post<PreviewLinkedInTemplateResult>('/api/v1/admin/linkedin/template/preview', draft ?? {});
  }

  getJobImageBlob(jobId: number) {
    return this.http.get(`/api/v1/admin/jobs/${jobId}/linkedin/image`, { responseType: 'blob' });
  }

  publishJob(jobId: number) {
    return this.http.post<LinkedInPublishJobResult>(`/api/v1/admin/jobs/${jobId}/linkedin/publish`, {});
  }
}
