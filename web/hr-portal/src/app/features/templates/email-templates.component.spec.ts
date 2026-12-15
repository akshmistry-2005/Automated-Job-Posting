import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { EmailTemplatesComponent } from './email-templates.component';

describe('EmailTemplatesComponent (FR-TPL-01, FR-TPL-02, FR-TPL-03, TC-EML-02)', () => {
  it('Should_InsertPlaceholderShowUnknownTokenErrorAndPreview_When_EditingTemplates', async () => {
    const { fixture } = await render(EmailTemplatesComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/templates').flush([
      {
        templateType: 'ApplicantConfirmation',
        name: 'Applicant Confirmation',
        subject: 'Application Received — {{job_title}}',
        bodyHtml: '<p>Hi {{candidate_name}}</p>',
        updatedAt: '2026-12-08T10:00:00Z',
      },
      {
        templateType: 'Shortlist',
        name: 'Shortlist Notification',
        subject: 'Shortlisted — {{job_title}}',
        bodyHtml: '<p>Congrats {{candidate_name}}</p>',
        updatedAt: '2026-12-08T10:00:00Z',
      },
    ]);
    httpMock.expectOne('/api/v1/admin/placeholders').flush([
      { token: 'candidate_name', filledFrom: 'Applicant Full Name', example: 'Riya Patel' },
      { token: 'job_title', filledFrom: 'Job Title', example: 'Senior .NET Developer' },
    ]);
    fixture.detectChanges();

    // Insert placeholder token into body
    fireEvent.click(screen.getByRole('button', { name: '{{job_title}}' }));
    fixture.detectChanges();
    const bodyBox = screen.getByLabelText('Body HTML') as HTMLTextAreaElement;
    expect(bodyBox.value).toContain('{{job_title}}');

    // Attempt save with unknown token -> displays backend validation message
    fireEvent.input(bodyBox, { target: { value: '<p>Hi {{foo}}</p>' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save Template' }));

    const putReq = httpMock.expectOne('/api/v1/admin/templates/ApplicantConfirmation');
    expect(putReq.request.method).toBe('PUT');
    putReq.flush(
      { error: { code: 'UNKNOWN_PLACEHOLDER', message: 'Unknown placeholder token(s): foo.' } },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();
    expect(screen.getByText(/Unknown placeholder token\(s\): foo\./)).toBeTruthy();

    // Preview with sample data
    fireEvent.click(screen.getByRole('button', { name: 'Preview with Sample Data' }));
    const previewReq = httpMock.expectOne('/api/v1/admin/templates/ApplicantConfirmation/preview');
    previewReq.flush({
      subject: 'Application Received — Senior .NET Developer',
      bodyHtml: '<html><body>Preview HTML</body></html>',
    });
    fixture.detectChanges();
    expect(screen.getByText(/Application Received — Senior .NET Developer/)).toBeTruthy();

    httpMock.verify();
  });
});
