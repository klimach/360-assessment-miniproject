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
  selector: 'app-employee-report',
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
      <a mat-button [routerLink]="['/admin/cycles', id()]" class="back">
        <mat-icon>arrow_back</mat-icon>
        {{ report.value()?.cycleName ?? ('nav.cycles' | t) }}
      </a>
      @if (report.isLoading() && !report.hasValue()) {
        <app-loading />
      } @else if (errorMessage(); as message) {
        <app-load-error [message]="message" (retry)="report.reload()" />
      } @else if (report.value(); as value) {
        <app-page-header [title]="value.revieweeName" [subtitle]="value.cycleName" />
        <app-report-view [report]="value" selfAnswersTitle="report.selfAnswers" />
      }
    </div>
  `,
  styles: `
    .back {
      margin: -8px 0 8px -12px;
    }
  `,
})
export class EmployeeReport {
  private readonly notifier = inject(Notifier);

  readonly id = input.required({ transform: numberAttribute });
  readonly employeeId = input.required({ transform: numberAttribute });

  protected readonly report = httpResource<Report>(
    () => `/api/cycles/${this.id()}/reports/${this.employeeId()}`,
  );
  protected readonly errorMessage = computed(() => {
    const error = this.report.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
}
