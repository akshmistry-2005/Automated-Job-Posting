import { HttpErrorResponse } from '@angular/common/http';

export interface ApiErrorDetail {
  code: string;
  message: string;
  fields?: Record<string, string[]>;
}

export interface ApiErrorResponse {
  error: ApiErrorDetail;
}

export function extractApiError(err: unknown): ApiErrorDetail {
  if (err instanceof HttpErrorResponse) {
    const body = err.error as Partial<ApiErrorResponse> | null;
    if (body?.error?.message) {
      return {
        code: body.error.code ?? 'ERROR',
        message: body.error.message,
        fields: body.error.fields,
      };
    }
    if (err.status === 0) {
      return { code: 'NETWORK_ERROR', message: 'Unable to reach the platform API.' };
    }
  }
  return { code: 'UNKNOWN_ERROR', message: 'An unexpected error occurred.' };
}
