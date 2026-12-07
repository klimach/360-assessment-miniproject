import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { I18n } from '../i18n/i18n';
import { TranslationKey } from '../i18n/en';
import { ApiError, toApiError } from './problem';

@Injectable({ providedIn: 'root' })
export class Notifier {
  private readonly snackBar = inject(MatSnackBar);
  private readonly i18n = inject(I18n);

  info(key: TranslationKey): void {
    this.show(this.i18n.t(key));
  }

  error(error: unknown): ApiError {
    const apiError = toApiError(error);
    if (apiError.status !== 401) this.show(this.describe(apiError), 'error');
    return apiError;
  }

  describe(error: ApiError): string {
    if (error.status === 0) return this.i18n.t('error.network');
    if (error.detail) return error.detail;
    const key = `error.${error.status}`;
    if (this.i18n.has(key)) return this.i18n.t(key);
    const fieldMessages = Object.values(error.fieldErrors).flat();
    return fieldMessages.length ? fieldMessages.join(' ') : this.i18n.t('error.generic');
  }

  private show(message: string, kind: 'info' | 'error' = 'info'): void {
    this.snackBar.open(message, this.i18n.t('common.close'), {
      duration: kind === 'error' ? 8000 : 4000,
      panelClass: kind === 'error' ? 'snack-error' : undefined,
    });
  }
}
