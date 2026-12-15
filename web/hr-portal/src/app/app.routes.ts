import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';
import { ShellComponent } from './layout/shell/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'jobs' },
      {
        path: 'jobs',
        loadComponent: () =>
          import('./features/jobs/job-posting-list.component').then((m) => m.JobPostingListComponent),
      },
      {
        path: 'jobs/new',
        loadComponent: () =>
          import('./features/jobs/post-job.component').then((m) => m.PostJobComponent),
      },
      {
        path: 'jobs/:id/edit',
        loadComponent: () =>
          import('./features/jobs/post-job.component').then((m) => m.PostJobComponent),
      },
      {
        path: 'jobs/:id/preview',
        loadComponent: () =>
          import('./features/jobs/job-preview.component').then((m) => m.JobPreviewComponent),
      },
      {
        path: 'jobs/:id/platforms',
        loadComponent: () =>
          import('./features/platform-posting/platform-posting.component').then((m) => m.PlatformPostingComponent),
      },
      {
        path: 'posted-jobs',
        loadComponent: () =>
          import('./features/posted-jobs/posted-jobs.component').then((m) => m.PostedJobsComponent),
      },
      {
        path: 'posted-jobs/:id/applications',
        loadComponent: () =>
          import('./features/applications/applications-list.component').then((m) => m.ApplicationsListComponent),
      },
      {
        path: 'posted-jobs/:id/shortlisted',
        loadComponent: () =>
          import('./features/shortlist/shortlisted-candidates.component').then((m) => m.ShortlistedCandidatesComponent),
      },
      {
        path: 'posted-jobs/:id/shortlisted/email',
        loadComponent: () =>
          import('./features/emails/compose-email.component').then((m) => m.ComposeEmailComponent),
      },
      {
        path: 'posted-jobs/:id/shortlisted/interview',
        loadComponent: () =>
          import('./features/interviews/interview-email.component').then((m) => m.InterviewEmailComponent),
      },
      {
        path: 'applications/:id',
        loadComponent: () =>
          import('./features/applications/candidate-details.component').then((m) => m.CandidateDetailsComponent),
      },
      {
        path: 'interviews',
        loadComponent: () =>
          import('./features/interviews/interview-schedule.component').then((m) => m.InterviewScheduleComponent),
      },
      {
        path: 'evaluation',
        loadComponent: () =>
          import('./features/evaluation/evaluation-jobs.component').then((m) => m.EvaluationJobsComponent),
      },
      {
        path: 'evaluation/:jobId',
        loadComponent: () =>
          import('./features/evaluation/evaluation-detail.component').then((m) => m.EvaluationDetailComponent),
      },
      {
        path: 'evaluation/:jobId/offer/:applicationId',
        loadComponent: () =>
          import('./features/evaluation/offer-letter.component').then((m) => m.OfferLetterComponent),
      },
      {
        path: 'hr-verification',
        loadComponent: () =>
          import('./features/hr-verification/hr-verification-list.component').then((m) => m.HrVerificationListComponent),
      },
      {
        path: 'hr-verification/:id',
        loadComponent: () =>
          import('./features/hr-verification/hr-verification-detail.component').then((m) => m.HrVerificationDetailComponent),
      },
      {
        path: 'templates',
        loadComponent: () =>
          import('./features/templates/email-templates.component').then((m) => m.EmailTemplatesComponent),
      },
      {
        path: 'templates/linkedin',
        loadComponent: () =>
          import('./features/linkedin/linkedin-template.component').then((m) => m.LinkedInTemplateComponent),
      },
      {
        path: 'templates/:type',
        loadComponent: () =>
          import('./features/templates/email-templates.component').then((m) => m.EmailTemplatesComponent),
      },
      {
        path: 'setup',
        loadComponent: () => import('./features/setup/setup.component').then((m) => m.SetupComponent),
      },
    ],
  },
  { path: '**', redirectTo: 'jobs' },
];
