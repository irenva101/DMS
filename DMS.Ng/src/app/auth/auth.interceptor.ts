import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

// Sends the token with every API call; an expired or rejected token goes back to the login page
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const token = auth.accessToken;
  const authorized = token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      // A wrong password on the login page is also a 401, but there is nothing to log out of
      if (error instanceof HttpErrorResponse && error.status === 401 && token) auth.logout();
      return throwError(() => error);
    })
  );
};
