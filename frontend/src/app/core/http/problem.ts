import { HttpErrorResponse } from '@angular/common/http';

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

export interface ApiError {
  status: number;
  detail: string | null;
  fieldErrors: Record<string, string[]>;
}

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: -1, detail: null, fieldErrors: {} };
  }
  const body = isProblem(error.error) ? error.error : {};
  const fieldErrors: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(body.errors ?? {})) {
    fieldErrors[normalizeKey(key)] = messages;
  }
  return { status: error.status, detail: body.detail ?? null, fieldErrors };
}

export function fieldError(error: ApiError | null, key: string): string | null {
  return error?.fieldErrors[normalizeKey(key)]?.join(' ') ?? null;
}

function normalizeKey(key: string): string {
  return key.replace(/^\$\./, '').toLowerCase();
}

function isProblem(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null;
}
