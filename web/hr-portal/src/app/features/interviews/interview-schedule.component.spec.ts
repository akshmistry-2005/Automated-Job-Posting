import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { InterviewScheduleComponent } from './interview-schedule.component';

describe('InterviewScheduleComponent (FR-INT-07)', () => {
  it('Should_RenderInterviewScheduleTableWithIstDatesAndMeetLinks_When_Loaded', async () => {
    const { fixture } = await render(InterviewScheduleComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/interviews').flush([
      {
        id: 11,
        jobId: 7,
        jobCode: 'JOB0007',
        jobTitle: 'Senior .NET Developer',
        mode: 'Online',
        startsAtUtc: '2026-12-12T05:30:00Z',
        endsAtUtc: '2026-12-12T06:15:00Z',
        dateIst: '12-12-2026',
        timeIst: '11:00 AM to 11:45 AM IST',
        address: null,
        meetingLink: 'https://meet.google.com/abc-defg-hij',
        candidates: [
          {
            applicationId: 1,
            applicationCode: 'APP-2026-0001',
            fullName: 'Asha Patel',
            email: 'asha@example.com',
            status: 'InterviewScheduled',
          },
        ],
      },
    ]);
    fixture.detectChanges();

    expect(screen.getByText('JOB0007')).toBeTruthy();
    expect(screen.getByText('12-12-2026')).toBeTruthy();
    expect(screen.getByText('11:00 AM to 11:45 AM IST')).toBeTruthy();
    expect(screen.getByText('Asha Patel')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Join Meet' })).toBeTruthy();

    httpMock.verify();
  });
});
