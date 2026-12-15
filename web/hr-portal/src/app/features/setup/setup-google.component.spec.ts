import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SetupComponent } from './setup.component';

describe('SetupComponent Google Tab (FR-SET-04)', () => {
  it('Should_DisplayConnectedAccountConnectAndDisconnectGoogle_When_GoogleTabOpened', async () => {
    const { fixture } = await render(SetupComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: convertToParamMap({ tab: 'google', google: 'connected' }),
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
    httpMock.expectOne('/api/v1/admin/settings/google').flush({
      oauthConfigured: true,
      connected: true,
      accountEmail: 'hr@pravion.example',
      connectedAt: '2026-12-08T10:00:00Z',
    });
    fixture.detectChanges();

    expect(screen.getByText(/Connected as hr@pravion\.example/)).toBeTruthy();
    expect(screen.getByText(/Google Calendar account connected successfully/)).toBeTruthy();

    fireEvent.click(screen.getByRole('button', { name: 'Disconnect' }));
    const delReq = httpMock.expectOne('/api/v1/admin/settings/google');
    expect(delReq.request.method).toBe('DELETE');
    delReq.flush(null);
    fixture.detectChanges();

    expect(screen.getByText('Not connected')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Connect with Google' })).toBeTruthy();
    httpMock.verify();
  });
});
