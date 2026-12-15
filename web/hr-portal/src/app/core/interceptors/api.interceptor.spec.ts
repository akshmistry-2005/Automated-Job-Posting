import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { apiInterceptor } from './api.interceptor';

describe('apiInterceptor (FR-AUTH-01, FR-AUTH-06)', () => {
  it('Should_AttachBaseUrlCredentialsAndCsrfHeader_When_MutatingRequestSent', () => {
    document.cookie = 'platform.csrf=test-csrf-token-123';

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });

    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);

    http.post('/api/v1/admin/settings/origins', { origins: [] }).subscribe();

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/api/v1/admin/settings/origins`);
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('x-csrf-token')).toBe('test-csrf-token-123');
    req.flush({ origins: [] });
    httpMock.verify();
  });
});
