import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { Report } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { ReportView } from '../../shared/report/report-view';
import { LoadError, Loading } from '../../shared/state';

@Component({
  selector: 'app-my-report',
  imports: [
    MatButtonModule,
    MatIconModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    ReportView,
    Loading,
    LoadError,
  ],
  template: `
    <div class="page">
      <a mat-button routerLink="/reports" class="back">
        <mat-icon>arrow_back</mat-icon>
        {{ 'nav.reports' | t }}
      </a>
      @if (report.isLoading() && !report.hasValue()) {
        <app-loading />
      } @else if (errorMessage(); as message) {
        <app-load-error [message]="message" (retry)="report.reload()" />
      } @else if (report.value(); as value) {
        <app-page-header [title]="value.cycleName" [subtitle]="value.revieweeName" />
        <app-report-view [report]="value" />
      }
    </div>
  `,
  styles: `
    .back {
      margin: -8px 0 8px -12px;
    }
  `,
})
export class MyReport {
  private readonly notifier = inject(Notifier);

  readonly cycleId = input.required({ transform: numberAttribute });

  protected readonly report = httpResource<Report>(() => `/api/my/reports/${this.cycleId()}`);
  protected readonly errorMessage = computed(() => {
    const error = this.report.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
}
