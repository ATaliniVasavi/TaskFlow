import { HttpErrorResponse } from '@angular/common/http';

export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const message = error.error?.message ?? error.error?.title ?? error.error?.detail;
    if (message) return message;
    return 'Unable to connect to TaskFlow API. Check the configured API address and confirm the backend is running.';
  }
  return 'Something went wrong. Please try again.';
}

