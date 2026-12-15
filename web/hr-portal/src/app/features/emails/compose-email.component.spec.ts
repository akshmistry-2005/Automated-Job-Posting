import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ComposeEmailComponent } from './compose-email.component';

describe('ComposeEmailComponent (FR-SHL-02, FR-SHL-03, FR-SHL-05, TC-EML-04, TC-EML-07, TC-EML-08)', () => {
  it('Should_ShowSetupLinkOn409SendBulkEmailAndRetryFailedRow_When_Operated', async () => {
    const { fixture } = await render(ComposeEmailComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: '5' }),
              queryParamMap: convertToParamMap({ ids: '1,2' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/jobs/5/shortlisted').flush([
      { id: 1, fullName: 'Asha Patel', email: 'asha@example.com', totalExperienceYears: 4 },
      { id: 2, fullName: 'Ravi Kumar', email: 'ravi@example.com', totalExperienceYears: 5 },
    ]);
    httpMock.expectOne('/api/v1/admin/placeholders').flush([
      { token: 'candidate_name', filledFrom: 'Applicant Full Name', example: 'Asha' },
    ]);
    httpMock.expectOne('/api/v1/admin/emails').flush([
      {
        id: 77,
        emailType: 'Shortlist',
        applicationId: 1,
        toEmail: 'asha@example.com',
        subject: 'Shortlisted',
        status: 'Failed',
        attempts: 3,
        lastError: 'SMTP timeout',
        queuedAt: '2026-12-08T10:00:00Z',
        sentAt: null,
      },
    ]);
    fixture.detectChanges();

    // 409 EMAIL_NOT_CONFIGURED shows link to Setup Email tab
    fireEvent.click(screen.getByRole('button', { name: 'Send Bulk Email (2)' }));
    const sendFail = httpMock.expectOne('/api/v1/admin/jobs/5/emails/shortlist');
    sendFail.flush(
      { error: { code: 'EMAIL_NOT_CONFIGURED', message: 'Email mailbox is not configured.' } },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();
    expect(screen.getByRole('link', { name: 'Configure Email Settings' })).toBeTruthy();

    // Retry failed log row
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    const retryReq = httpMock.expectOne('/api/v1/admin/emails/77/retry');
    expect(retryReq.request.method).toBe('POST');
    retryReq.flush({
      id: 77,
      emailType: 'Shortlist',
      applicationId: 1,
      toEmail: 'asha@example.com',
      subject: 'Shortlisted',
      status: 'Queued',
      attempts: 0,
      lastError: null,
      queuedAt: '2026-12-08T10:00:00Z',
      sentAt: null,
    });
    fixture.detectChanges();
    expect(screen.getByText('Queued')).toBeTruthy();

    httpMock.verify();
  });
});
