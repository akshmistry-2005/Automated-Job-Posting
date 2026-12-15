import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface CompanyProfile {
  companyName: string;
  address: string;
  contactEmail: string;
  hrName: string;
  hrEmail: string;
  careerSiteBaseUrl: string;
  jobIdPadWidth: number;
  hasLogo: boolean;
  logoUrl: string | null;
}

export interface UpdateCompanyProfilePayload {
  companyName: string;
  address: string;
  contactEmail: string;
  hrName: string;
  hrEmail: string;
  careerSiteBaseUrl: string;
  jobIdPadWidth: number;
}

export interface OriginsResponse {
  origins: string[];
}

@Injectable({ providedIn: 'root' })
export class SetupApiService {
  private readonly http = inject(HttpClient);

  getCompanyProfile() {
    return this.http.get<CompanyProfile>('/api/v1/admin/settings/company');
  }

  updateCompanyProfile(payload: UpdateCompanyProfilePayload) {
    return this.http.put<CompanyProfile>('/api/v1/admin/settings/company', payload);
  }

  uploadLogo(file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<CompanyProfile>('/api/v1/admin/settings/logo', form);
  }

  logoFullUrl(cacheBust = Date.now()): string {
    return `${environment.apiBaseUrl}/api/v1/admin/settings/logo?v=${cacheBust}`;
  }

  getOrigins() {
    return this.http.get<OriginsResponse>('/api/v1/admin/settings/origins');
  }

  updateOrigins(origins: string[]) {
    return this.http.put<OriginsResponse>('/api/v1/admin/settings/origins', { origins });
  }
}
