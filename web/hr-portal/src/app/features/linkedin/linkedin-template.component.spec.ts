import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen } from '@testing-library/angular';
import { LinkedInTemplateComponent } from './linkedin-template.component';

describe('LinkedInTemplateComponent', () => {
  it('Should_LoadTemplatePreviewAndSave_When_Opened', async () => {
    const { fixture } = await render(LinkedInTemplateComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    httpMock.expectOne('/api/v1/admin/linkedin/placeholders').flush([
      { token: 'job_id', filledFrom: 'Job -> Job ID', example: 'JOB0001' },
      { token: 'job_designation', filledFrom: 'Job -> Designation', example: 'Software Engineer II' },
    ]);
    httpMock.expectOne('/api/v1/admin/linkedin/template').flush({
      name: 'Default LinkedIn Job Post',
      captionTemplate: 'Hiring {{job_id}} - {{apply_url}}',
      imageSvgTemplate: '<svg><text>{{job_id}}</text></svg>',
      visualConfig: {
        backgroundStart: '#0f172a',
        backgroundEnd: '#1e3a8a',
        accentColor: '#f97316',
        badgeText: "WE'RE HIRING",
        footerText: 'Apply now',
        showDepartment: true,
        showSkills: true,
        useCustomSvg: false,
      },
      updatedAt: '2026-12-09T12:00:00Z',
    });

    const previewReq = httpMock.expectOne('/api/v1/admin/linkedin/template/preview');
    previewReq.flush({
      caption: 'Hiring JOB0001 - http://localhost:4000/careers/JOB0001?src=linkedin',
      imageSvg: '<svg><text>JOB0001</text></svg>',
      imageBase64Png: 'iVBORw0KGgo=',
    });
    fixture.detectChanges();

    expect(screen.getByText(/Hiring JOB0001/)).toBeTruthy();

    fireEvent.click(screen.getByRole('button', { name: 'Save Template' }));
    const saveReq = httpMock.expectOne('/api/v1/admin/linkedin/template');
    expect(saveReq.request.method).toBe('PUT');
    saveReq.flush({
      name: 'Default LinkedIn Job Post',
      captionTemplate: 'Hiring {{job_id}} - {{apply_url}}',
      imageSvgTemplate: '<svg><text>{{job_id}}</text></svg>',
      visualConfig: {
        backgroundStart: '#0f172a',
        backgroundEnd: '#1e3a8a',
        accentColor: '#f97316',
        badgeText: "WE'RE HIRING",
        footerText: 'Apply now',
        showDepartment: true,
        showSkills: true,
        useCustomSvg: false,
      },
      updatedAt: '2026-12-09T12:05:00Z',
    });

    httpMock.expectOne('/api/v1/admin/linkedin/template/preview').flush({
      caption: 'Hiring JOB0001 - http://localhost:4000/careers/JOB0001?src=linkedin',
      imageSvg: '<svg><text>JOB0001</text></svg>',
      imageBase64Png: 'iVBORw0KGgo=',
    });
    fixture.detectChanges();
    httpMock.verify();
  });
});
