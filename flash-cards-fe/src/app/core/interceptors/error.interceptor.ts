import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../services/toast.service';
import { inject } from '@angular/core';
import { SKIP_ERROR_TOAST } from '../tokens';
import { ApiProblem, ValidationProblem } from '../models';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && !req.context.get(SKIP_ERROR_TOAST)) {
        toast.error(getErrorMessage(error));
      }

      return throwError(() => error);
    }),
  );
};

function getErrorMessage(error: HttpErrorResponse): string {
  if (error.status === 0) {
    return 'Unable to connect to the server.';
  }

  const problem = error.error as ApiProblem | null;

  if (!problem) {
    return 'An unexpected error occurred.';
  }

  if (isValidationProblem(problem)) {
    const messages = Object.values(problem.errors).flat();

    return messages.length > 0 ? messages.join(' ') : (problem.detail ?? problem.title);
  }

  return problem.detail ?? problem.title;
}

function isValidationProblem(problem: ApiProblem): problem is ValidationProblem {
  return 'errors' in problem;
}
