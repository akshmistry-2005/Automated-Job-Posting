import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { EvaluationJobsComponent } from './evaluation-jobs.component';
import { OfferLetterComponent } from './offer-letter.component';

describe('Evaluation & Offer Components (FR-EVA-01 to FR-EVA-05, TC-EVA-05)', () => {
  it('Should_RenderEvaluationJobCardsWithScheduledCounts_When_Loaded', async () => {
    const { fixture } = await render(EvaluationJobsComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/evaluation/jobs').flush([
      {
        jobId: 7,
        jobCode: 'JOB0007',
        jobTitle: 'Senior .NET Developer',
        status: 'OPEN',
        vacancies: 2,
        interviewScheduledCount: 3,
        hiredCount: 1,
      },
    ]);
    fixture.detectChanges();

    expect(screen.getByText('JOB0007')).toBeTruthy();
    expect(screen.getByText('Evaluate (3)')).toBeTruthy();
    httpMock.verify();
  });

  it('Should_ShowVacancyWarningLoadOfferTemplateAndSendHire_When_ComposingOffer', async () => {
    const { fixture } = await render(OfferLetterComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'hr-verification/:id', children: [] }]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ jobId: '7', applicationId: '2' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/jobs/7/evaluation').flush({
      jobId: 7,
      jobCode: 'JOB0007',
      jobTitle: 'Senior .NET Developer',
      vacancies: 1,
      hiredCount: 1,
      vacancyWarning: true,
      candidates: [
        {
          applicationId: 2,
          applicationCode: 'APP-2026-0002',
          fullName: 'Asha Patel',
          email: 'asha@example.com',
          totalExperienceYears: 4,
          skills: '.NET',
          status: 'InterviewScheduled',
          evaluationRating: 5,
          evaluationNote: 'Strong architecture',
        },
      ],
    });
    httpMock.expectOne('/api/v1/admin/templates').flush([
      {
        templateType: 'OfferLetter',
        name: 'Offer Letter',
        subject: 'Offer of employment: {{job_title}}',
        bodyHtml: '<p>Dear {{candidate_name}}, join {{joining_date}}</p>',
        updatedAt: '2026-12-08T10:00:00Z',
      },
    ]);
    httpMock.expectOne('/api/v1/admin/placeholders').flush([
      { token: 'joining_date', filledFrom: 'Joining Date', example: '04-01-2027' },
    ]);
    fixture.detectChanges();

    expect(screen.getByText(/Vacancy Warning:/)).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'Send Offer & Hire' }));

    const hireReq = httpMock.expectOne('/api/v1/admin/applications/2/hire');
    expect(hireReq.request.method).toBe('POST');
    hireReq.flush({
      applicationId: 2,
      offerId: 4,
      onboardingCaseId: 9,
      status: 'Hired',
      joiningDate: '2027-01-04',
      vacancyWarning: true,
      hiredCount: 2,
      vacancies: 1,
    });
    fixture.detectChanges();

    httpMock.verify();
  });
});
