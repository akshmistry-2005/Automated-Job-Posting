import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { InterviewEmailComponent } from './interview-email.component';

describe('InterviewEmailComponent (FR-INT-01, FR-INT-02, FR-INT-03, TC-INT-03, TC-INT-04)', () => {
  it('Should_ShowManualFallbackOn409AndPrefillCompanyAddressOnOffline_When_Scheduling', async () => {
    const { fixture } = await render(InterviewEmailComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: '7' }),
              queryParamMap: convertToParamMap({ ids: '1' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/jobs/7/applications').flush({
      jobId: 7,
      jobCode: 'JOB0007',
      jobTitle: 'Senior .NET Developer',
      items: [
        {
          id: 1,
          applicationCode: 'APP-2026-0001',
          fullName: 'Asha Patel',
          email: 'asha@example.com',
          totalExperienceYears: 4,
          skillsText: '.NET',
          sourceLabel: 'Career Website',
          createdAt: '2026-12-08T08:00:00Z',
          status: 'Shortlisted',
        },
      ],
    });
    httpMock.expectOne('/api/v1/admin/settings/company').flush({
      companyName: 'Pravion',
      address: 'Level 6, Orion Business Towers',
      contactEmail: 'careers@pravion.example',
      hrName: 'Neha',
      hrEmail: 'hr@pravion.example',
      careerSiteBaseUrl: 'http://localhost:4000',
      jobIdPadWidth: 4,
      hasLogo: false,
      logoUrl: null,
    });
    httpMock.expectOne('/api/v1/admin/settings/google').flush({
      oauthConfigured: true,
      connected: false,
      accountEmail: null,
      connectedAt: null,
    });
    httpMock.expectOne('/api/v1/admin/placeholders').flush([
      { token: 'interview_location', filledFrom: 'Meet or Address', example: 'https://meet.google.com/abc' },
    ]);
    fixture.detectChanges();

    // Online send fails with 409 GOOGLE_NOT_CONNECTED -> displays setup link & manual link hint
    fireEvent.click(screen.getByRole('button', { name: 'Send Interview Email (1)' }));
    const failReq = httpMock.expectOne('/api/v1/admin/jobs/7/interviews');
    failReq.flush(
      { error: { code: 'GOOGLE_NOT_CONNECTED', message: 'Google Calendar is not connected.' } },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();
    expect(screen.getByRole('link', { name: 'Open Google Setup' })).toBeTruthy();

    // Switch to Offline -> company address auto-filled
    fireEvent.change(screen.getByLabelText('Mode'), { target: { value: 'Offline' } });
    fixture.detectChanges();
    const addrInput = screen.getByLabelText('Office Address') as HTMLInputElement;
    expect(addrInput.value).toBe('Level 6, Orion Business Towers');

    httpMock.verify();
  });
});
