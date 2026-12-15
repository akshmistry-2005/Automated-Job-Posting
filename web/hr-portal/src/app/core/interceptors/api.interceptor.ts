import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';

const MUTATING_METHODS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

export function readCookie(name: string): string | null {
  if (typeof document === 'undefined') {
    return null;
  }

  const prefix = `${name}=`;
  const parts = document.cookie.split(';');
  for (const part of parts) {
    const trimmed = part.trim();
    if (trimmed.startsWith(prefix)) {
      return decodeURIComponent(trimmed.slice(prefix.length));
    }
  }
  return null;
}

export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);

  const url = req.url.startsWith('/api/') ? `${environment.apiBaseUrl}${req.url}` : req.url;

  let headers = req.headers;
  if (MUTATING_METHODS.has(req.method.toUpperCase())) {
    const csrf = readCookie('platform.csrf');
    if (csrf) {
      headers = headers.set('x-csrf-token', csrf);
    }
  }

  const cloned = req.clone({
    url,
    headers,
    withCredentials: true,
  });

  return next(cloned).pipe(
    catchError((err: unknown) => {
      if (
        err instanceof HttpErrorResponse &&
        err.status === 401 &&
        !req.url.includes('/api/v1/auth/login') &&
        !req.url.includes('/api/v1/auth/me')
      ) {
        authService.clearSessionAndRedirect();
      }
      return throwError(() => err);
    }),
  );
};
