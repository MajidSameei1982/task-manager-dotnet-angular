import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.token();
  const authed = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authed).pipe(
    catchError((error: unknown) => {
      const signingIn = request.url.includes('/auth/login') || request.url.includes('/auth/register');
      if (error instanceof HttpErrorResponse && error.status === 401 && !signingIn) {
        auth.logout();
      }
      return throwError(() => error);
    }),
  );
};
