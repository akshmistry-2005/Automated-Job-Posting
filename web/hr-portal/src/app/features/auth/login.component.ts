import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { extractApiError } from '../../core/models/api-error.model';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="min-h-screen flex items-center justify-center bg-[var(--page)] p-6">
      <div class="w-full max-w-md bg-white border border-[var(--line)] rounded-[6px] p-8 shadow-sm">
        <div class="flex items-center gap-3 mb-6">
          <div class="w-10 h-10 rounded-[4px] bg-[var(--brand)] text-white flex items-center justify-center font-bold text-[18px]">
            JP
          </div>
          <div>
            <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">HR Portal Sign In</h1>
            <p class="m-0 text-[13px] text-[var(--muted)]">Automated Job Posting &amp; Recruitment Platform</p>
          </div>
        </div>

        @if (errorMessage(); as err) {
          <div
            role="alert"
            class="mb-4 px-3 py-2.5 rounded-[4px] border border-[var(--danger)] bg-[#FEF2F2] text-[var(--danger)] text-[13px]"
          >
            {{ err }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-4" novalidate>
          <div>
            <label for="login-email" class="block text-[13px] font-semibold mb-1">Email</label>
            <input
              id="login-email"
              type="email"
              class="form-input"
              formControlName="email"
              autocomplete="email"
              placeholder="hr@company.example"
            />
          </div>

          <div>
            <label for="login-password" class="block text-[13px] font-semibold mb-1">Password</label>
            <input
              id="login-password"
              type="password"
              class="form-input"
              formControlName="password"
              autocomplete="current-password"
            />
          </div>

          <button type="submit" class="btn btn-primary w-full mt-2" [disabled]="submitting()">
            {{ submitting() ? 'Signing in...' : 'Sign in' }}
          </button>
        </form>
      </div>
    </div>
  `,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Please enter a valid email and password.');
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        this.submitting.set(false);
        void this.router.navigate(['/jobs']);
      },
      error: (err) => {
        this.submitting.set(false);
        this.errorMessage.set(extractApiError(err).message);
      },
    });
  }
}
