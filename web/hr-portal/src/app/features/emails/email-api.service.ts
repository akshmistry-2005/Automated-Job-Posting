import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export type SmtpSecurityMode = 'STARTTLS' | 'SSL' | 'NONE';
export type EmailTemplateType = 'ApplicantConfirmation' | 'Shortlist' | 'Interview' | 'OfferLetter';
export type EmailOutboxStatus = 'Queued' | 'Sending' | 'Sent' | 'Failed';

export interface EmailConnection {
  configured: boolean;
  host: string;
  port: number;
  security: SmtpSecurityMode;
  username: string;
  hasPassword: boolean;
  fromName: string;
  fromAddress: string;
  lastTestAt: string | null;
  lastTestOk: boolean | null;
}

export interface UpsertEmailConnectionPayload {
  host: string;
  port: number;
  security: SmtpSecurityMode;
  username: string;
  password: string | null;
  fromName: string;
  fromAddress: string;
}

export interface SendTestEmailResult {
  ok: boolean;
  error: string | null;
}

export interface SetupChecklist {
  emailConfigured: boolean;
  templatesConfigured: boolean;
  googleConfigured: boolean;
}

export interface PlaceholderInfo {
  token: string;
  filledFrom: string;
  example: string;
}

export interface EmailTemplate {
  templateType: EmailTemplateType;
  name: string;
  subject: string;
  bodyHtml: string;
  updatedAt: string;
}

export interface UpdateEmailTemplatePayload {
  name: string;
  subject: string;
  bodyHtml: string;
}

export interface PreviewEmailResult {
  subject: string;
  bodyHtml: string;
}

export interface SendShortlistEmailPayload {
  applicationIds: number[];
  subject: string;
  bodyHtml: string;
}

export interface PreviewBulkEmailPayload {
  applicationId: number;
  subject: string;
  bodyHtml: string;
}

export interface EmailLogItem {
  id: number;
  emailType: EmailTemplateType;
  applicationId: number | null;
  toEmail: string;
  subject: string;
  status: EmailOutboxStatus;
  attempts: number;
  lastError: string | null;
  queuedAt: string;
  sentAt: string | null;
}

@Injectable({ providedIn: 'root' })
export class EmailApiService {
  private readonly http = inject(HttpClient);

  getEmailConnection() {
    return this.http.get<EmailConnection>('/api/v1/admin/settings/email');
  }

  saveEmailConnection(payload: UpsertEmailConnectionPayload) {
    return this.http.put<EmailConnection>('/api/v1/admin/settings/email', payload);
  }

  sendTestEmail() {
    return this.http.post<SendTestEmailResult>('/api/v1/admin/settings/email/test', {});
  }

  getChecklist() {
    return this.http.get<SetupChecklist>('/api/v1/admin/settings/checklist');
  }

  getPlaceholders() {
    return this.http.get<PlaceholderInfo[]>('/api/v1/admin/placeholders');
  }

  listTemplates() {
    return this.http.get<EmailTemplate[]>('/api/v1/admin/templates');
  }

  updateTemplate(type: EmailTemplateType, payload: UpdateEmailTemplatePayload) {
    return this.http.put<EmailTemplate>(`/api/v1/admin/templates/${type}`, payload);
  }

  previewTemplate(type: EmailTemplateType, draft: UpdateEmailTemplatePayload) {
    return this.http.post<PreviewEmailResult>(`/api/v1/admin/templates/${type}/preview`, draft);
  }

  previewShortlistEmail(jobId: number, payload: PreviewBulkEmailPayload) {
    return this.http.post<PreviewEmailResult>(`/api/v1/admin/jobs/${jobId}/emails/shortlist/preview`, payload);
  }

  sendShortlistEmails(jobId: number, payload: SendShortlistEmailPayload) {
    return this.http.post<EmailLogItem[]>(`/api/v1/admin/jobs/${jobId}/emails/shortlist`, payload);
  }

  listEmails() {
    return this.http.get<EmailLogItem[]>('/api/v1/admin/emails');
  }

  retryEmail(outboxId: number) {
    return this.http.post<EmailLogItem>(`/api/v1/admin/emails/${outboxId}/retry`, {});
  }
}
