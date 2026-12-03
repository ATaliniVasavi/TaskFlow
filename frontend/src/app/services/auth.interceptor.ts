import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const isTaskFlowApi = request.url.startsWith(environment.apiBaseUrl);
  const isPublicAuthRequest = /\/auth\/(?:login|register|refresh|logout|forgot-password|verify-reset-otp|reset-password)$/.test(request.url);
  const token = auth.accessToken;

  if (!isTaskFlowApi || isPublicAuthRequest || !token) return next(request);

  const authorizedRequest = request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  return next(authorizedRequest).pipe(catchError((error: unknown) => {
    if (!(error instanceof HttpErrorResponse) || error.status !== 401) return throwError(() => error);

    return auth.refreshSession().pipe(
      switchMap(session => next(request.clone({ setHeaders: { Authorization: `Bearer ${session.accessToken}` } }))),
      catchError(refreshError => {
        auth.logout();
        return throwError(() => refreshError);
      })
    );
  }));
};

