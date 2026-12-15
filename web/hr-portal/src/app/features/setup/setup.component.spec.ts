import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SetupComponent } from './setup.component';

describe('SetupComponent (FR-SET-01, FR-SET-05, FR-SET-07)', () => {
  it('Should_LoadCompanyProfileAndAllowUpdatingOrigins_When_Rendered', async () => {
    const { fixture } = await render(SetupComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);

    const companyReq = httpMock.expectOne('/api/v1/admin/settings/company');
    companyReq.flush({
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

    const originsReq = httpMock.expectOne('/api/v1/admin/settings/origins');
    originsReq.flush({ origins: ['http://localhost:4000'] });
    fixture.detectChanges();

    expect(screen.getByText(/Preview: JOB0001/)).toBeTruthy();

    // Switch to Website origins tab
    fireEvent.click(screen.getByRole('tab', { name: 'Website origins' }));
    fixture.detectChanges();
    expect(screen.getByText('http://localhost:4000')).toBeTruthy();

    fireEvent.input(screen.getByLabelText('New website origin'), {
      target: { value: 'https://careers.pravion.com/' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Add Origin' }));
    fireEvent.click(screen.getByRole('button', { name: 'Save Allowed Origins' }));

    const putOrigins = httpMock.expectOne('/api/v1/admin/settings/origins');
    expect(putOrigins.request.method).toBe('PUT');
    expect(putOrigins.request.body).toEqual({
      origins: ['http://localhost:4000', 'https://careers.pravion.com'],
    });
    putOrigins.flush({ origins: ['http://localhost:4000', 'https://careers.pravion.com'] });
    fixture.detectChanges();

    httpMock.verify();
  });
});
