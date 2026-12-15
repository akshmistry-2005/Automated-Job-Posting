import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ApplicationsListComponent } from './applications-list.component';

describe('ApplicationsListComponent (FR-APP-03, FR-APP-05)', () => {
  it('Should_FilterBySourceChip_When_ChipClicked', async () => {
    const { fixture } = await render(ApplicationsListComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '5' }) } },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const initialReq = httpMock.expectOne('/api/v1/admin/jobs/5/applications');
    initialReq.flush({
      jobId: 5,
      jobCode: 'JOB0005',
      jobTitle: 'Backend Engineer',
      jobStatus: 'OPEN',
      items: [
        {
          id: 1,
          applicationCode: 'APP-2026-0001',
          fullName: 'Riya Patel',
          email: 'riya@example.com',
          totalExperienceYears: 4,
          skills: '.NET',
          sourceLabel: 'LinkedIn',
          createdAt: '2026-12-04T09:00:00Z',
          status: 'Applied',
        },
      ],
    });
    fixture.detectChanges();

    expect(screen.getByText('APP-2026-0001')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'View Candidate Details' })).toBeTruthy();

    fireEvent.click(screen.getByRole('button', { name: 'LinkedIn' }));
    const filteredReq = httpMock.expectOne('/api/v1/admin/jobs/5/applications?source=LinkedIn');
    filteredReq.flush({
      jobId: 5,
      jobCode: 'JOB0005',
      jobTitle: 'Backend Engineer',
      jobStatus: 'OPEN',
      items: [],
    });
    fixture.detectChanges();

    httpMock.verify();
  });
});
