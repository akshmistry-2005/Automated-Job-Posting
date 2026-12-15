import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { LoginComponent } from './login.component';

describe('LoginComponent (FR-AUTH-01)', () => {
  it('Should_ShowValidationError_When_SubmittedEmpty', async () => {
    await render(LoginComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(screen.getByRole('alert').textContent).toContain('Please enter a valid email and password.');
  });

  it('Should_PostLoginAndNavigateToJobs_When_ValidCredentialsSubmitted', async () => {
    await render(LoginComponent, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });

    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fireEvent.input(screen.getByLabelText('Email'), { target: { value: 'hr@pravion.example' } });
    fireEvent.input(screen.getByLabelText('Password'), { target: { value: 'PravionPass!123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }));

    const req = httpMock.expectOne('/api/v1/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush({
      userId: 1,
      email: 'hr@pravion.example',
      fullName: 'Neha Kulkarni',
      tenantId: 1,
      tenantSlug: 'pravion',
      companyName: 'Pravion Technologies',
    });

    expect(navSpy).toHaveBeenCalledWith(['/jobs']);
    httpMock.verify();
  });
});
