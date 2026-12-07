import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatRippleModule } from '@angular/material/core';
import { RouterLink } from '@angular/router';
import { MyReportItem } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';

@Component({
  selector: 'app-my-reports',
  imports: [
    MatIconModule,
    MatRippleModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    EmptyState,
    Loading,
    LoadError,
  ],
  template: `
    <div class="page">
      <app-page-header [title]="'nav.reports' | t" [subtitle]="'reports.subtitle' | t" />

      @if (reports.isLoading() && !reports.hasValue()) {
        <app-loading />
      } @else if (errorMessage(); as message) {
        <app-load-error [message]="message" (retry)="reports.reload()" />
      } @else {
        @for (item of reports.value(); track item.cycleId) {
          <a class="card item" matRipple [routerLink]="[item.cycleId]">
            <span class="icon"><mat-icon>insights</mat-icon></span>
            <span class="text">
              <span class="title">{{ item.cycleName }}</span>
              <span class="caption">{{ 'reports.open' | t }}</span>
            </span>
            <mat-icon class="arrow">chevron_right</mat-icon>
          </a>
        } @empty {
          <div class="card">
            <app-empty-state
              icon="insights"
              [title]="'reports.emptyTitle' | t"
              [message]="'reports.emptyText' | t"
            />
          </div>
        }
      }
    </div>
  `,
  styles: `
    .item {
      position: relative;
      display: flex;
      align-items: center;
      gap: 16px;
      padding: 18px 20px;
      margin-bottom: 12px;
      color: inherit;
      text-decoration: none;
      overflow: hidden;
      transition: box-shadow 0.2s;
    }
    .item:hover {
      box-shadow: var(--app-shadow-hover);
    }
    .icon {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      border-radius: 12px;
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    .text {
      display: flex;
      flex: 1;
      flex-direction: column;
    }
    .title {
      font: var(--mat-sys-title-medium);
    }
    .caption {
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }
    .arrow {
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class MyReports {
  private readonly notifier = inject(Notifier);

  protected readonly reports = httpResource<MyReportItem[]>(() => '/api/my/reports', {
    defaultValue: [],
  });
  protected readonly errorMessage = computed(() => {
    const error = this.reports.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
}
