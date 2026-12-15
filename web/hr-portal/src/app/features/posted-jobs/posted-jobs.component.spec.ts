import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { PostedJobsComponent } from './posted-jobs.component';

describe('PostedJobsComponent (FR-APP-01, FR-APP-02)', () => {
  it('Should_RenderJobCardsWithCountsAndOpenViewJdDialog_When_Loaded', async () => {
    const { fixture } = await render(PostedJobsComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const req = httpMock.expectOne('/api/v1/admin/posted-jobs');
    req.flush([
      {
        id: 1,
        jobCode: 'JOB0001',
        status: 'OPEN',
        title: 'Senior .NET Developer',
        descriptionHtml: '<p>Lead backend architecture.</p>',
        location: 'Ahmedabad',
        platforms: ['CAREER_PAGE', 'LINKEDIN'],
        postingDate: '2026-12-04',
        vacancies: 2,
        totalApplications: 5,
        shortlistedCount: 2,
      },
    ]);
    fixture.detectChanges();

    expect(screen.getByText('JOB0001')).toBeTruthy();
    expect(screen.getByText('View Shortlisted 2 Candidates')).toBeTruthy();
    expect(screen.getByText('View 5 Applications')).toBeTruthy();

    fireEvent.click(screen.getByRole('button', { name: 'View JD' }));
    fixture.detectChanges();
    expect(screen.getByRole('dialog')).toBeTruthy();
    expect(screen.getByText('Lead backend architecture.')).toBeTruthy();

    httpMock.verify();
  });
});
