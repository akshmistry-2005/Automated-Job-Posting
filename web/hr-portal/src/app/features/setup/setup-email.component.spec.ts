import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SetupComponent } from './setup.component';

describe('SetupComponent Email Tab (FR-SET-02, FR-SET-06)', () => {
  it('Should_LoadSaveAndTestSmtpConnection_When_EmailTabOpened', async () => {
    const { fixture } = await render(SetupComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: convertToParamMap({ tab: 'email' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/settings/company').flush({
      companyName: 'Pravion Technologies',
      address: 'Ahmedabad',
      contactEmail: 'careers@pravion.example',
      hrName: 'Neha Kulkarni',
      hrEmail: 'hr@pravion.example',
      careerSiteBaseUrl: 'http://localhost:4000',
      jobIdPadWidth: 4,
      hasLogo: false,
      logoUrl: null,
    });
    httpMock.expectOne('/api/v1/admin/settings/origins').flush({ origins: [] });
    httpMock.expectOne('/api/v1/admin/settings/email').flush({
      configured: false,
      host: '',
      port: 587,
      security: 'STARTTLS',
      username: '',
      hasPassword: false,
      fromName: '',
      fromAddress: '',
      lastTestAt: null,
      lastTestOk: null,
    });
    httpMock.expectOne('/api/v1/admin/settings/checklist').flush({
      emailConfigured: false,
      templatesConfigured: true,
      googleConfigured: false,
    });
    fixture.detectChanges();

    fireEvent.input(screen.getByLabelText('SMTP Host'), { target: { value: '127.0.0.1' } });
    fireEvent.input(screen.getByLabelText('SMTP Port'), { target: { value: '1025' } });
    fireEvent.change(screen.getByLabelText('Security'), { target: { value: 'NONE' } });
    fireEvent.input(screen.getByLabelText('From Name'), { target: { value: 'Pravion Careers' } });
    fireEvent.input(screen.getByLabelText('From Address'), { target: { value: 'careers@pravion.example' } });

    fireEvent.click(screen.getByRole('button', { name: 'Save Email Settings' }));
    const putEmail = httpMock.expectOne('/api/v1/admin/settings/email');
    expect(putEmail.request.method).toBe('PUT');
    putEmail.flush({
      configured: true,
      host: '127.0.0.1',
      port: 1025,
      security: 'NONE',
      username: '',
      hasPassword: true,
      fromName: 'Pravion Careers',
      fromAddress: 'careers@pravion.example',
      lastTestAt: null,
      lastTestOk: null,
    });
    httpMock.expectOne('/api/v1/admin/settings/checklist').flush({
      emailConfigured: true,
      templatesConfigured: true,
      googleConfigured: false,
    });
    fixture.detectChanges();

    fireEvent.click(screen.getByRole('button', { name: 'Send Test Email' }));
    const testReq = httpMock.expectOne('/api/v1/admin/settings/email/test');
    expect(testReq.request.method).toBe('POST');
    testReq.flush({ ok: true, error: null });
    fixture.detectChanges();
    expect(screen.getByText(/Test email sent successfully!/)).toBeTruthy();

    httpMock.verify();
  });
});
