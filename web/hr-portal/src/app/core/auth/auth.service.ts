import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, firstValueFrom, of, tap } from 'rxjs';
import { ChangePasswordPayload, CurrentUser, LoginPayload } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _user = signal<CurrentUser | null>(null);
  private readonly _initialized = signal(false);

  readonly user = this._user.asReadonly();
  readonly initialized = this._initialized.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null);

  async ensureLoaded(): Promise<CurrentUser | null> {
    if (this._initialized()) {
      return this._user();
    }

    const user = await firstValueFrom(
      this.http.get<CurrentUser>('/api/v1/auth/me').pipe(catchError(() => of(null))),
    );
    this._user.set(user);
    this._initialized.set(true);
    return user;
  }

  login(payload: LoginPayload) {
    return this.http.post<CurrentUser>('/api/v1/auth/login', payload).pipe(
      tap((user) => {
        this._user.set(user);
        this._initialized.set(true);
      }),
    );
  }

  logout() {
    return this.http.post<void>('/api/v1/auth/logout', null).pipe(
      tap(() => {
        this.clearSessionAndRedirect();
      }),
      catchError(() => {
        this.clearSessionAndRedirect();
        return of(undefined);
      }),
    );
  }

  changePassword(payload: ChangePasswordPayload) {
    return this.http.post<void>('/api/v1/auth/change-password', payload);
  }

  clearSessionAndRedirect(): void {
    this._user.set(null);
    this._initialized.set(true);
    void this.router.navigate(['/login']);
  }
}
