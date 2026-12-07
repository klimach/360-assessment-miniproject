import { Component, computed, input } from '@angular/core';
import { CycleStatus } from '../core/api/models';
import { TranslatePipe } from '../core/i18n/i18n';
import { BadgeTone, StatusBadge } from './status-badge';

const TONES: Record<CycleStatus, BadgeTone> = {
  Draft: 'neutral',
  Active: 'info',
  Closed: 'success',
};

const ICONS: Record<CycleStatus, string> = {
  Draft: 'edit_note',
  Active: 'play_circle',
  Closed: 'lock',
};

@Component({
  selector: 'app-cycle-status',
  imports: [StatusBadge, TranslatePipe],
  template: `
    <app-status-badge [tone]="tone()" [icon]="icon()">
      {{ 'cycleStatus.' + status() | t }}
    </app-status-badge>
  `,
})
export class CycleStatusBadge {
  readonly status = input.required<CycleStatus>();
  protected readonly tone = computed(() => TONES[this.status()]);
  protected readonly icon = computed(() => ICONS[this.status()]);
}
