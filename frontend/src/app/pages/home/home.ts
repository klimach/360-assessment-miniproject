import { Component, computed, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatRippleModule } from '@angular/material/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../core/auth/auth';
import { I18n, TranslatePipe } from '../../core/i18n/i18n';
import { NAV_ITEMS } from '../../core/layout/nav';
import { PageHeader } from '../../shared/page-header';

@Component({
  selector: 'app-home',
  imports: [MatCardModule, MatIconModule, MatRippleModule, RouterLink, TranslatePipe, PageHeader],
  template: `
    <div class="page">
      <app-page-header
        [title]="i18n.t('home.greeting', { name: firstName() })"
        [subtitle]="'home.subtitle' | t"
      />
      <div class="grid">
        @for (item of items(); track item.path) {
          <a class="tile" matRipple [routerLink]="item.path">
            <span class="tile-icon" [class.admin]="item.admin">
              <mat-icon>{{ item.icon }}</mat-icon>
            </span>
            <span class="tile-text">
              <span class="tile-title">{{ item.label | t }}</span>
              @if (item.description) {
                <span class="tile-description">{{ item.description | t }}</span>
              }
            </span>
            <mat-icon class="tile-arrow">chevron_right</mat-icon>
          </a>
        }
      </div>
    </div>
  `,
  styleUrl: './home.scss',
})
export class Home {
  private readonly auth = inject(Auth);
  protected readonly i18n = inject(I18n);

  protected readonly firstName = computed(() => this.auth.fullName().split(' ')[0] ?? '');
  protected readonly items = computed(() =>
    NAV_ITEMS.filter((item) => item.path !== '/' && (!item.admin || this.auth.isAdmin())),
  );
}
