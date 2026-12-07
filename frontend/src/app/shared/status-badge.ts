import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

export type BadgeTone = 'success' | 'warning' | 'info' | 'neutral';

@Component({
  selector: 'app-status-badge',
  imports: [MatIconModule],
  template: `
    @if (icon()) {
      <mat-icon>{{ icon() }}</mat-icon>
    } @else {
      <span class="dot"></span>
    }
    <span><ng-content /></span>
  `,
  host: { '[class]': '"tone-" + tone()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 10px;
      border-radius: 999px;
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
      --tone: var(--mat-sys-outline);
      color: var(--tone);
      background: color-mix(in srgb, var(--tone) 12%, transparent);
    }
    mat-icon {
      width: 16px;
      height: 16px;
      font-size: 16px;
    }
    .dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: currentColor;
    }
    :host(.tone-success) {
      --tone: light-dark(#1b7f4b, #6fd69c);
    }
    :host(.tone-warning) {
      --tone: light-dark(#9a5b00, #f3b866);
    }
    :host(.tone-info) {
      --tone: var(--mat-sys-primary);
    }
    :host(.tone-neutral) {
      --tone: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class StatusBadge {
  readonly tone = input<BadgeTone>('neutral');
  readonly icon = input<string | null>(null);
}
