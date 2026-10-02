import { HttpClient, HttpContext, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../services/toast.service';
import { errorInterceptor } from './error.interceptor';
import { SKIP_ERROR_TOAST } from '../tokens';
import { ApiProblem } from '../models';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let toast: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        {
          provide: ToastService,
          useValue: {
            error: vi.fn(),
          },
        },
      ],
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    toast = TestBed.inject(ToastService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should display a toast for an HTTP error', () => {
    const problem: ApiProblem = {
      title: 'Request failed',
      status: 500,
      detail: 'Something went wrong.',
    };

    http.get('/test').subscribe({
      error: () => {},
    });

    const req = httpMock.expectOne('/test');

    req.flush(problem, {
      status: 500,
      statusText: 'Internal Server Error',
    });

    expect(toast.error).toHaveBeenCalledWith('Something went wrong.');
  });

  it('should not display a toast when SKIP_ERROR_TOAST is set', () => {
    http
      .get('/test', {
        context: new HttpContext().set(SKIP_ERROR_TOAST, true),
      })
      .subscribe({
        error: () => {},
      });

    const req = httpMock.expectOne('/test');

    req.flush(
      {
        title: 'Conflict',
        status: 409,
      },
      {
        status: 409,
        statusText: 'Conflict',
      },
    );

    expect(toast.error).not.toHaveBeenCalled();
  });

  it('should rethrow the original HTTP error', () => {
    let receivedError: unknown;

    http.get('/test').subscribe({
      error: (err) => {
        receivedError = err;
      },
    });

    const req = httpMock.expectOne('/test');

    req.flush(
      {
        title: 'Bad Request',
        status: 400,
      },
      {
        status: 400,
        statusText: 'Bad Request',
      },
    );

    expect(receivedError).toBeInstanceOf(HttpErrorResponse);
  });

  it('should pass successful responses through without showing a toast', () => {
    let result: unknown;

    http.get('/test').subscribe((value) => {
      result = value;
    });

    const req = httpMock.expectOne('/test');

    req.flush({ value: 123 });

    expect(result).toEqual({ value: 123 });
    expect(toast.error).not.toHaveBeenCalled();
  });
});
