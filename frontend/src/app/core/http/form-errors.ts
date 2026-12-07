import { AbstractControl, FormGroup } from '@angular/forms';
import { ApiError } from './problem';

export function applyServerErrors(form: FormGroup, error: ApiError): string[] {
  const controls = new Map(
    Object.entries(form.controls).map(([name, control]) => [name.toLowerCase(), control]),
  );
  const unmatched: string[] = [];
  for (const [key, messages] of Object.entries(error.fieldErrors)) {
    const control = controls.get(key);
    if (control) {
      control.setErrors({ ...control.errors, server: messages.join(' ') });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }
  return unmatched;
}

export function serverError(control: AbstractControl): string | null {
  return (control.errors?.['server'] as string | undefined) ?? null;
}

export function formErrorMessages(
  form: FormGroup,
  error: ApiError,
  describe: (error: ApiError) => string,
): string[] {
  if (!Object.keys(error.fieldErrors).length) return [describe(error)];
  return applyServerErrors(form, error);
}
