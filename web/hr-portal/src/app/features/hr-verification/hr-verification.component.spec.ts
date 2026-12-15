import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { HrVerificationDetailComponent } from './hr-verification-detail.component';
import { HrVerificationListComponent } from './hr-verification-list.component';

describe('HR Verification Components (FR-ONB-02 to FR-ONB-06, TC-ONB-06)', () => {
  it('Should_RenderProgressXOf3InCasesTable_When_Loaded', async () => {
    const { fixture } = await render(HrVerificationListComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/onboarding').flush([
      {
        id: 9,
        applicationId: 2,
        applicationCode: 'APP-2026-0002',
        candidateName: 'Asha Patel',
        jobCode: 'JOB0007',
        jobTitle: 'Senior .NET Developer',
        joiningDate: '2027-01-04',
        verifiedCount: 2,
        totalDocuments: 3,
        status: 'InProgress',
      },
    ]);
    fixture.detectChanges();

    expect(screen.getByText('JOB0007')).toBeTruthy();
    expect(screen.getByText('Asha Patel')).toBeTruthy();
    expect(screen.getByText('04-01-2027')).toBeTruthy();
    expect(screen.getByText('2 of 3')).toBeTruthy();
    httpMock.verify();
  });

  it('Should_ShowProgressDisableCompleteUntilReadyAndUpdateAfterVerification_When_OperatingDetail', async () => {
    const { fixture } = await render(HrVerificationDetailComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: '9' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/onboarding/9').flush({
      id: 9,
      applicationId: 2,
      applicationCode: 'APP-2026-0002',
      candidateName: 'Asha Patel',
      candidateEmail: 'asha@example.com',
      jobCode: 'JOB0007',
      jobTitle: 'Senior .NET Developer',
      joiningDate: '2027-01-04',
      status: 'InProgress',
      createdAt: '2026-12-08T10:00:00Z',
      completedAt: null,
      canComplete: false,
      documents: [
        { docType: 'ID_PROOF', status: 'Verified', remark: null, verifiedBy: 'hr@pravion.example', verifiedAt: '2026-12-08T10:05:00Z', files: [] },
        { docType: 'EDUCATION', status: 'Pending', remark: null, verifiedBy: null, verifiedAt: null, files: [] },
        { docType: 'PREV_EMPLOYMENT', status: 'NotApplicable', remark: 'Fresher', verifiedBy: 'hr@pravion.example', verifiedAt: '2026-12-08T10:05:00Z', files: [] },
      ],
    });
    fixture.detectChanges();

    expect(screen.getByText('2 of 3')).toBeTruthy();
    const completeBtn = screen.getByRole('button', { name: 'Mark Onboarding Complete' }) as HTMLButtonElement;
    expect(completeBtn.disabled).toBe(true);

    // Click Verify on 2nd doc (EDUCATION)
    const verifyButtons = screen.getAllByRole('button', { name: 'Verify' });
    fireEvent.click(verifyButtons[1]);

    const putStatus = httpMock.expectOne('/api/v1/admin/onboarding/9/documents/EDUCATION/status');
    expect(putStatus.request.method).toBe('PUT');
    putStatus.flush({
      docType: 'EDUCATION',
      status: 'Verified',
      remark: '',
      verifiedBy: 'hr@pravion.example',
      verifiedAt: '2026-12-08T10:10:00Z',
      files: [],
    });

    httpMock.expectOne('/api/v1/admin/onboarding/9').flush({
      id: 9,
      applicationId: 2,
      applicationCode: 'APP-2026-0002',
      candidateName: 'Asha Patel',
      candidateEmail: 'asha@example.com',
      jobCode: 'JOB0007',
      jobTitle: 'Senior .NET Developer',
      joiningDate: '2027-01-04',
      status: 'InProgress',
      createdAt: '2026-12-08T10:00:00Z',
      completedAt: null,
      canComplete: true,
      documents: [
        { docType: 'ID_PROOF', status: 'Verified', remark: null, verifiedBy: 'hr@pravion.example', verifiedAt: '2026-12-08T10:05:00Z', files: [] },
        { docType: 'EDUCATION', status: 'Verified', remark: null, verifiedBy: 'hr@pravion.example', verifiedAt: '2026-12-08T10:10:00Z', files: [] },
        { docType: 'PREV_EMPLOYMENT', status: 'NotApplicable', remark: 'Fresher', verifiedBy: 'hr@pravion.example', verifiedAt: '2026-12-08T10:05:00Z', files: [] },
      ],
    });
    fixture.detectChanges();

    expect(screen.getByText('3 of 3')).toBeTruthy();
    expect((screen.getByRole('button', { name: 'Mark Onboarding Complete' }) as HTMLButtonElement).disabled).toBe(false);
    httpMock.verify();
  });
});
