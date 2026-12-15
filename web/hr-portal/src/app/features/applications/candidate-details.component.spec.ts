import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { CandidateDetailsComponent } from './candidate-details.component';

describe('CandidateDetailsComponent (TC-APP-07, FR-APP-06, FR-APP-07)', () => {
  it('Should_ShowCloseShortlistRejectAndUpdateStatusOnShortlist_When_Rendered', async () => {
    const { fixture } = await render(CandidateDetailsComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '9' }) } },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const detailReq = httpMock.expectOne('/api/v1/admin/applications/9');
    detailReq.flush({
      id: 9,
      jobId: 5,
      jobCode: 'JOB0005',
      jobTitle: 'Backend Engineer',
      applicationCode: 'APP-2026-0009',
      fullName: 'Riya Patel',
      email: 'riya@example.com',
      totalExperienceYears: 4,
      skills: '.NET, MySQL',
      sourceLabel: 'LinkedIn',
      utmSource: 'linkedin',
      utmMedium: 'job_listing',
      utmCampaign: 'JOB0005',
      consentAcceptedAt: '2026-12-04T09:00:00Z',
      createdAt: '2026-12-04T09:00:00Z',
      status: 'Applied',
      resumeFileName: 'resume.pdf',
      coverLetterFileName: 'cover.pdf',
      history: [
        { fromStatus: null, toStatus: 'Applied', note: 'Submitted', changedBy: 'applicant', changedAt: '2026-12-04T09:00:00Z' },
      ],
    });
    fixture.detectChanges();

    expect(screen.getByRole('link', { name: 'Close' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Shortlist Candidate' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Reject' })).toBeTruthy();
    expect(screen.getByText('Applied')).toBeTruthy();

    // Click Shortlist Candidate
    fireEvent.click(screen.getByRole('button', { name: 'Shortlist Candidate' }));
    const shortlistReq = httpMock.expectOne('/api/v1/admin/applications/9/shortlist');
    expect(shortlistReq.request.method).toBe('POST');
    shortlistReq.flush({
      id: 9,
      jobId: 5,
      jobCode: 'JOB0005',
      jobTitle: 'Backend Engineer',
      applicationCode: 'APP-2026-0009',
      fullName: 'Riya Patel',
      email: 'riya@example.com',
      totalExperienceYears: 4,
      skills: '.NET, MySQL',
      sourceLabel: 'LinkedIn',
      utmSource: 'linkedin',
      utmMedium: 'job_listing',
      utmCampaign: 'JOB0005',
      consentAcceptedAt: '2026-12-04T09:00:00Z',
      createdAt: '2026-12-04T09:00:00Z',
      status: 'Shortlisted',
      resumeFileName: 'resume.pdf',
      coverLetterFileName: 'cover.pdf',
      history: [
        { fromStatus: 'Applied', toStatus: 'Shortlisted', note: null, changedBy: '1', changedAt: '2026-12-04T10:00:00Z' },
      ],
    });
    fixture.detectChanges();

    expect(screen.getByText('Shortlisted')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Shortlist Candidate' })).toBeNull();
    httpMock.verify();
  });
});
