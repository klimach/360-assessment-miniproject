import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { I18n, TranslatePipe } from '../i18n/i18n';
import { Theme, ThemeMode } from '../theme/theme';
import { TranslationKey } from '../i18n/en';

@Component({
  selector: 'app-preferences',
  imports: [MatButtonModule, MatIconModule, MatMenuModule, MatTooltipModule, TranslatePipe],
  template: `
    <button
      mat-button
      class="lang"
      (click)="i18n.toggle()"
      [matTooltip]="'lang.switch' | t"
      [attr.aria-label]="'lang.switch' | t"
    >
      {{ i18n.lang() === 'uk' ? 'UA' : 'EN' }}
    </button>
    <button
      mat-icon-button
      [matMenuTriggerFor]="themeMenu"
      [matTooltip]="'theme.title' | t"
      [attr.aria-label]="'theme.title' | t"
    >
      <mat-icon>{{ theme.icon() }}</mat-icon>
    </button>
    <mat-menu #themeMenu="matMenu">
      @for (mode of theme.modes; track mode) {
        <button mat-menu-item (click)="theme.mode.set(mode)">
          <mat-icon>{{ theme.icon(mode) }}</mat-icon>
          <span>{{ label(mode) | t }}</span>
          @if (theme.mode() === mode) {
            <mat-icon class="check">check</mat-icon>
          }
        </button>
      }
    </mat-menu>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 4px;
    }
    .lang {
      min-width: 48px;
      font-weight: 600;
      letter-spacing: 0.04em;
    }
    .check {
      margin-left: 16px;
      margin-right: 0;
      color: var(--mat-sys-primary);
    }
  `,
})
export class PreferencesMenu {
  protected readonly i18n = inject(I18n);
  protected readonly theme = inject(Theme);

  protected label(mode: ThemeMode): TranslationKey {
    return `theme.${mode}`;
  }
}
