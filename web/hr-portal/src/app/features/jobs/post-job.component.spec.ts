import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { PostJobComponent } from './post-job.component';

describe('PostJobComponent (TC-JOB-09, FR-JOB-02, FR-JOB-03)', () => {
  it('Should_LockJobIdDefaultTodayAndNavigateOnSaveAndPreview_When_FormSubmitted', async () => {
    const { fixture } = await render(PostJobComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const nextIdReq = httpMock.expectOne('/api/v1/admin/jobs/next-id');
    nextIdReq.flush({ jobCode: 'JOB0001' });
    fixture.detectChanges();

    const jobIdInput = screen.getByLabelText('Job ID') as HTMLInputElement;
    expect(jobIdInput.readOnly).toBe(true);
    expect(jobIdInput.value).toBe('JOB0001');

    const dateInput = screen.getByLabelText('Posting Date') as HTMLInputElement;
    expect(dateInput.value).toMatch(/^\d{4}-\d{2}-\d{2}$/);

    // Submit empty -> per-field error shown
    fireEvent.click(screen.getByRole('button', { name: 'Save and Preview' }));
    fixture.detectChanges();
    expect(screen.getByText('Title is required.')).toBeTruthy();

    // Fill valid fields
    fireEvent.input(screen.getByLabelText('Job Title'), { target: { value: 'Senior .NET Developer' } });
    fireEvent.input(screen.getByLabelText('Department'), { target: { value: 'Engineering' } });
    fireEvent.input(screen.getByLabelText('Designation'), { target: { value: 'Manager' } });
    fireEvent.input(screen.getByLabelText('Location'), { target: { value: 'Ahmedabad' } });
    fireEvent.input(screen.getByLabelText('Years of Experience'), { target: { value: '3-5 years' } });
    fireEvent.input(screen.getByLabelText('Number of Vacancies'), { target: { value: '2' } });
    fireEvent.input(screen.getByLabelText('Skills (comma-separated)'), { target: { value: '.NET, MySQL' } });
    fireEvent.input(screen.getByLabelText('Job Description HTML'), { target: { value: '<p>Build APIs</p>' } });

    fireEvent.click(screen.getByRole('button', { name: 'Save and Preview' }));

    const createReq = httpMock.expectOne('/api/v1/admin/jobs');
    expect(createReq.request.method).toBe('POST');
    createReq.flush({
      id: 11,
      jobCode: 'JOB0001',
      postingDate: dateInput.value,
      title: 'Senior .NET Developer',
      department: 'Engineering',
      designation: 'Manager',
      location: 'Ahmedabad',
      yearsOfExperience: '3-5 years',
      vacancies: 2,
      skills: ['.NET', 'MySQL'],
      descriptionHtml: '<p>Build APIs</p>',
      descriptionText: 'Build APIs',
      platforms: ['CAREER_PAGE'],
      status: 'DRAFT',
      confirmedAt: null,
      closedAt: null,
      updatedAt: '2026-12-04T09:00:00Z',
    });

    expect(navSpy).toHaveBeenCalledWith(['/jobs', 11, 'preview']);
    httpMock.verify();
  });
});
