import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Observable, filter, switchMap } from 'rxjs';
import { CycleDetails } from '../../core/api/models';
import { I18n } from '../../core/i18n/i18n';
import { confirm } from '../../shared/confirm-dialog';

@Injectable({ providedIn: 'root' })
export class CycleActions {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);
  private readonly i18n = inject(I18n);

  start(cycle: { id: number; name: string }): Observable<CycleDetails> {
    return confirm(this.dialog, {
      title: this.i18n.t('cycles.startTitle', { name: cycle.name }),
      message: this.i18n.t('cycles.startText'),
      confirm: this.i18n.t('cycles.start'),
    }).pipe(
      filter(Boolean),
      switchMap(() => this.http.post<CycleDetails>(`/api/cycles/${cycle.id}/start`, null)),
    );
  }

  close(cycle: { id: number; name: string }): Observable<CycleDetails> {
    return confirm(this.dialog, {
      title: this.i18n.t('cycles.closeTitle', { name: cycle.name }),
      message: this.i18n.t('cycles.closeText'),
      confirm: this.i18n.t('cycles.close'),
      danger: true,
    }).pipe(
      filter(Boolean),
      switchMap(() => this.http.post<CycleDetails>(`/api/cycles/${cycle.id}/close`, null)),
    );
  }
}
