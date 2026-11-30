import { HttpErrorResponse } from '@angular/common/http';

interface ProblemBody {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

export function apiError(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }

  if (error.status === 0) {
    return 'The API is unreachable. Start the backend and try again.';
  }

  const body = error.error as ProblemBody | null;
  if (body && typeof body === 'object') {
    if (body.errors) {
      const messages = Object.values(body.errors).flat().filter(Boolean);
      if (messages.length) {
        return messages.join(' ');
      }
    }
    if (body.detail) {
      return body.detail;
    }
    if (body.title && error.status < 500) {
      return body.title;
    }
  }

  return fallback;
}
