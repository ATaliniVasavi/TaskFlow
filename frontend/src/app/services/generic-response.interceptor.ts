import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { map } from 'rxjs';

interface GenericResponseBody {
  status: boolean;
  data: unknown;
  message?: string | null;
}

function isGenericResponse(value: unknown): value is GenericResponseBody {
  return typeof value === 'object' && value !== null &&
    'status' in value && typeof value.status === 'boolean' && 'data' in value;
}

export const genericResponseInterceptor: HttpInterceptorFn = (request, next) => next(request).pipe(
  map(event => {
    if (!(event instanceof HttpResponse) || !isGenericResponse(event.body)) return event;
    if (!event.body.status)
      throw new HttpErrorResponse({ error: event.body, status: event.status, statusText: event.statusText, url: event.url ?? undefined });
    return event.clone({ body: event.body.data });
  })
);

