import { Component, input } from '@angular/core';

@Component({
  selector: 'app-logo',
  template: `
    <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 32 32" aria-hidden="true">
      <rect width="32" height="32" rx="9" class="bg" />
      <circle cx="16" cy="16" r="8.5" class="ring" />
      <circle cx="16" cy="7.5" r="2.6" class="dot" />
      <circle cx="23.4" cy="20.25" r="2.6" class="dot" />
      <circle cx="8.6" cy="20.25" r="2.6" class="dot" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
    }
    .bg {
      fill: var(--mat-sys-primary);
    }
    .ring {
      fill: none;
      stroke: var(--mat-sys-on-primary);
      stroke-width: 1.6;
      opacity: 0.55;
    }
    .dot {
      fill: var(--mat-sys-on-primary);
    }
  `,
})
export class Logo {
  readonly size = input(32);
}
