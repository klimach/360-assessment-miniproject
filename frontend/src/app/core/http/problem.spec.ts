import { HttpErrorResponse } from '@angular/common/http';
import { fieldError, toApiError } from './problem';

describe('toApiError', () => {
  it('reads detail and normalizes field keys', () => {
    const error = toApiError(
      new HttpErrorResponse({
        status: 400,
        error: { detail: 'Invalid', errors: { 'Answers[0].Rating': ['Out of range'] } },
      }),
    );

    expect(error.status).toBe(400);
    expect(error.detail).toBe('Invalid');
    expect(fieldError(error, 'answers[0].rating')).toBe('Out of range');
  });

  it('handles non-http errors', () => {
    expect(toApiError(new Error('boom')).status).toBe(-1);
  });
});
