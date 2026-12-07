import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Relation } from '../core/api/models';
import { TranslatePipe } from '../core/i18n/i18n';

const ICONS: Record<Relation, string> = {
  Self: 'person',
  Manager: 'supervisor_account',
  Peer: 'group',
  Subordinate: 'arrow_downward',
};

@Component({
  selector: 'app-relation-chip',
  imports: [MatIconModule, TranslatePipe],
  template: `
    <mat-icon>{{ icons[relation()] }}</mat-icon>
    <span>{{ (you() ? 'relation.you.' : 'relation.') + relation() | t }}</span>
  `,
  host: { '[class]': '"relation-" + relation().toLowerCase()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 10px 4px 8px;
      border-radius: 999px;
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface-variant);
    }
    mat-icon {
      width: 16px;
      height: 16px;
      font-size: 16px;
    }
    :host(.relation-self) {
      background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container);
    }
    :host(.relation-manager) {
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    :host(.relation-peer) {
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
  `,
})
export class RelationChip {
  readonly relation = input.required<Relation>();
  readonly you = input(false);
  protected readonly icons = ICONS;
}
