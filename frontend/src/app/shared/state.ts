import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TranslatePipe } from '../core/i18n/i18n';

@Component({
  selector: 'app-empty-state',
  imports: [MatIconModule],
  template: `
    <div class="icon">
      <mat-icon>{{ icon() }}</mat-icon>
    </div>
    <h2>{{ title() }}</h2>
    @if (message()) {
      <p>{{ message() }}</p>
    }
    <ng-content />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
      padding: 48px 24px;
    }
    .icon {
      display: grid;
      place-items: center;
      width: 64px;
      height: 64px;
      margin-bottom: 16px;
      border-radius: 50%;
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    h2 {
      margin: 0;
      font: var(--mat-sys-title-medium);
    }
    p {
      max-width: 420px;
      margin: 8px 0 0;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class EmptyState {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly message = input<string | null>(null);
}

@Component({
  selector: 'app-loading',
  imports: [MatProgressSpinnerModule],
  template: `<mat-spinner diameter="40" />`,
  styles: `
    :host {
      display: flex;
      justify-content: center;
      padding: 64px 0;
    }
  `,
})
export class Loading {}

@Component({
  selector: 'app-load-error',
  imports: [MatButtonModule, MatIconModule, TranslatePipe],
  template: `
    <mat-icon>cloud_off</mat-icon>
    <p>{{ message() }}</p>
    <button mat-stroked-button (click)="retry.emit()">{{ 'common.retry' | t }}</button>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      padding: 48px 24px;
      text-align: center;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class LoadError {
  readonly message = input.required<string>();
  readonly retry = output();
}
