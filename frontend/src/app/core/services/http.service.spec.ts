import { TestBed } from '@angular/core/testing';
import { HttpService } from './http.service';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { errorInterceptor } from '../interceptors';

describe('Http', () => {
  let service: HttpService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting()
      ]
    });
    service = TestBed.inject(HttpService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send request with method, url, payload, and observe full response', () => {
    service.request('POST', 'sync/changes', { sequence: 5 }).subscribe((response) => {
      expect(response.status).toBe(200);
      expect(response.body).toEqual({ success: true });
    });

    const req = httpMock.expectOne(`${service.baseUrl}/sync/changes`);

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ sequence: 5 });

    req.flush({ success: true }, { status: 200, statusText: 'OK' });
  });

  it('should allow requests without a payload', () => {
    service.request('DELETE', 'cards/123').subscribe();

    const req = httpMock.expectOne(`${service.baseUrl}/cards/123`);

    expect(req.request.method).toBe('DELETE');
    expect(req.request.body).toBeNull();

    req.flush(null);
  });
});
