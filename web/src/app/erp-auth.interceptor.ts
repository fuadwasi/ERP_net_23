import {
  HttpErrorResponse,
  HttpEvent,
  HttpHandler,
  HttpInterceptor,
  HttpRequest,
} from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { ApiError, ApiService } from './api.service';
import { I18nService } from './i18n.service';

/**
 * Adds the ERP JWT and current locale to requests issued through ABP's
 * RestService (generated proxies), and maps HTTP failures to the existing
 * ApiError contract used by the ERP screens.
 */
@Injectable()
export class ErpAuthInterceptor implements HttpInterceptor {
  private readonly api = inject(ApiService);
  private readonly i18n = inject(I18nService);

  intercept(req: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    const headers: Record<string, string> = {};
    if (!req.headers.has('Accept-Language')) {
      headers['Accept-Language'] = this.i18n.locale();
    }
    const token = this.api.token();
    if (token && !req.headers.has('Authorization')) {
      headers['Authorization'] = `Bearer ${token}`;
    }
    const request = Object.keys(headers).length ? req.clone({ setHeaders: headers }) : req;

    return next.handle(request).pipe(
      catchError((error: unknown) => {
        if (!(error instanceof HttpErrorResponse)) {
          return throwError(() => error);
        }
        const body = typeof error.error === 'object' && error.error !== null ? error.error : null;
        const code =
          (body && typeof body.code === 'string' && body.code) ||
          (error.status === 401 ? 'UNAUTHENTICATED' : `HTTP_${error.status}`);
        const message =
          (body && typeof body.message === 'string' && body.message) ||
          error.message ||
          `HTTP_${error.status}`;
        if (error.status === 401 && token) {
          this.api.handleUnauthorized();
        }
        return throwError(() => new ApiError(code, error.status, message));
      }),
    );
  }
}
