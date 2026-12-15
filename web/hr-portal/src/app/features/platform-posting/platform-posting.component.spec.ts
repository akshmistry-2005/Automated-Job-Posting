import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { PlatformPostingComponent } from './platform-posting.component';

describe('PlatformPostingComponent (FR-PLT-01, FR-PLT-02, FR-PLT-03)', () => {
  it('Should_ShowPlatformCardsCopyUrlsAndMarkLinkedInPosted_When_Loaded', async () => {
    const { fixture } = await render(PlatformPostingComponent, {
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ id: '7' }),
            },
          },
        },
      ],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/jobs/7/platform-posts').flush({
      jobId: 7,
      jobCode: 'JOB0007',
      jobTitle: 'Senior .NET Developer',
      jobStatus: 'OPEN',
      platforms: [
        {
          platform: 'CAREER_PAGE',
          platformLabel: 'Career Page',
          status: 'LIVE',
          applyUrl: 'http://localhost:4000/careers/JOB0007',
          listingText: 'Senior .NET Developer listing',
          externalUrl: null,
          postedAt: '2026-12-08T10:00:00Z',
        },
        {
          platform: 'LINKEDIN',
          platformLabel: 'LinkedIn',
          status: 'READY_TO_POST',
          applyUrl: 'http://localhost:4000/careers/JOB0007?src=linkedin&utm_source=linkedin&utm_medium=job_listing&utm_campaign=JOB0007',
          listingText: 'LinkedIn paste text',
          externalUrl: null,
          postedAt: null,
        },
      ],
    });
    httpMock.expectOne('/api/v1/admin/jobs/7/linkedin/image').flush(new Blob(['png'], { type: 'image/png' }));
    fixture.detectChanges();

    expect(screen.getByText('LIVE')).toBeTruthy();
    expect(screen.getByText('READY_TO_POST')).toBeTruthy();

    const extInput = screen.getByLabelText('LinkedIn external URL');
    fireEvent.input(extInput, { target: { value: 'https://www.linkedin.com/jobs/view/12345' } });
    fireEvent.click(screen.getByRole('button', { name: 'Mark as Posted' }));

    const postReq = httpMock.expectOne('/api/v1/admin/jobs/7/platform-posts/LINKEDIN/mark-posted');
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body).toEqual({ externalUrl: 'https://www.linkedin.com/jobs/view/12345' });
    postReq.flush({
      platform: 'LINKEDIN',
      platformLabel: 'LinkedIn',
      status: 'POSTED',
      applyUrl: 'http://localhost:4000/careers/JOB0007?utm_source=linkedin&utm_medium=job_listing&utm_campaign=JOB0007',
      listingText: 'LinkedIn paste text',
      externalUrl: 'https://www.linkedin.com/jobs/view/12345',
      postedAt: '2026-12-08T12:00:00Z',
    });
    fixture.detectChanges();

    expect(screen.getByText('POSTED')).toBeTruthy();
    httpMock.verify();
  });
});
