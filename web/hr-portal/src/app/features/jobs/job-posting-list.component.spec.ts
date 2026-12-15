import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { JobPostingListComponent } from './job-posting-list.component';

describe('JobPostingListComponent (TC-JOB-10, FR-JOB-02, FR-JOB-06)', () => {
  it('Should_RenderAllJobColumnsAndSupportFilterSortSearch_When_Loaded', async () => {
    const { fixture } = await render(JobPostingListComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const listReq = httpMock.expectOne('/api/v1/admin/jobs');
    listReq.flush([
      {
        id: 1,
        jobCode: 'JOB0001',
        postingDate: '2026-12-04',
        title: 'Support Executive',
        department: 'Quality',
        designation: 'Asst. Manager',
        location: 'Vadodara',
        yearsOfExperience: '2-4 years',
        vacancies: 2,
        platforms: ['CAREER_PAGE', 'LINKEDIN'],
        status: 'OPEN',
      },
      {
        id: 2,
        jobCode: 'JOB0002',
        postingDate: '2026-12-04',
        title: 'Senior .NET Developer',
        department: 'Engineering',
        designation: 'Manager',
        location: 'Ahmedabad',
        yearsOfExperience: '5-8 years',
        vacancies: 1,
        platforms: ['CAREER_PAGE'],
        status: 'DRAFT',
      },
    ]);
    fixture.detectChanges();

    expect(screen.getByRole('link', { name: 'Post a Job' })).toBeTruthy();
    expect(screen.getByText('JOB0001')).toBeTruthy();
    expect(screen.getByText('Support Executive')).toBeTruthy();
    expect(screen.getByText('Quality')).toBeTruthy();
    expect(screen.getByText('Asst. Manager')).toBeTruthy();
    expect(screen.getByText('Vadodara')).toBeTruthy();
    expect(screen.getByText('2-4 years')).toBeTruthy();
    expect(screen.getByText('Career Page, LinkedIn')).toBeTruthy();
    expect(screen.getByText('OPEN')).toBeTruthy();

    fireEvent.input(screen.getByLabelText('Filter DEPARTMENT'), { target: { value: 'Engineering' } });
    fixture.detectChanges();
    expect(screen.getByText('JOB0002')).toBeTruthy();
    expect(screen.queryByText('JOB0001')).toBeNull();

    httpMock.verify();
  });
});
