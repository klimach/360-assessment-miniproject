import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { TemplateDetails, TemplateListItem } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { formErrorMessages, serverError } from '../../core/http/form-errors';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';

@Component({
  selector: 'app-templates',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    EmptyState,
    Loading,
    LoadError,
  ],
  template: `
    <div class="page narrow">
      <app-page-header [title]="'nav.templates' | t" [subtitle]="'templates.subtitle' | t" />

      <div class="card form-card">
        <div class="form-card-head">
          <h2>{{ 'templates.new' | t }}</h2>
          <p>{{ 'templates.newHint' | t }}</p>
        </div>
        <form class="form-row" [formGroup]="form" (ngSubmit)="create()">
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>{{ 'common.name' | t }}</mat-label>
            <input matInput formControlName="name" maxlength="200" />
            @if (form.controls.name.hasError('required')) {
              <mat-error>{{ 'form.required' | t }}</mat-error>
            } @else if (server(form.controls.name); as message) {
              <mat-error>{{ message }}</mat-error>
            }
          </mat-form-field>
          <button mat-flat-button type="submit" [disabled]="saving()">
            <mat-icon>add</mat-icon>
            {{ 'common.create' | t }}
          </button>
        </form>
        @for (message of errors(); track message) {
          <div class="banner error" role="alert">
            <mat-icon>error</mat-icon><span>{{ message }}</span>
          </div>
        }
      </div>

      <div class="card list-card">
        @if (templates.isLoading() && !templates.hasValue()) {
          <app-loading />
        } @else if (errorMessage(); as message) {
          <app-load-error [message]="message" (retry)="templates.reload()" />
        } @else {
          <ul class="list">
            @for (t of sorted(); track t.id) {
              <li>
                <a class="row-link grow-link" [routerLink]="[t.id]">
                  <span class="list-icon"><mat-icon>quiz</mat-icon></span>
                  <span class="grow">
                    <div>{{ t.name }}</div>
                    <div class="muted">
                      {{ 'templates.questionCount' | t: { count: t.questionCount } }}
                    </div>
                  </span>
                  <mat-icon class="muted">chevron_right</mat-icon>
                </a>
              </li>
            } @empty {
              <app-empty-state icon="quiz" [title]="'templates.empty' | t" />
            }
          </ul>
        }
      </div>
    </div>
  `,
  styleUrl: '../../shared/styles/admin.scss',
  styles: `
    .narrow {
      max-width: 760px;
    }
    .list li {
      padding: 4px 0;
    }
    .grow-link {
      display: flex;
      flex: 1;
      align-items: center;
      gap: 14px;
      padding: 10px 12px;
    }
  `,
})
export class Templates {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  protected readonly templates = httpResource<TemplateListItem[]>(() => '/api/templates', {
    defaultValue: [],
  });
  protected readonly sorted = computed(() =>
    [...this.templates.value()].sort((a, b) => a.name.localeCompare(b.name)),
  );
  protected readonly errorMessage = computed(() => {
    const error = this.templates.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly server = serverError;

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
  });

  protected create(): void {
    const name = this.form.controls.name.value.trim();
    if (!name) {
      this.form.controls.name.setValue('');
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.http.post<TemplateDetails>('/api/templates', { name }).subscribe({
      next: (template) => {
        this.notifier.info('templates.created');
        this.router.navigate(['/admin/templates', template.id]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(
          formErrorMessages(this.form, toApiError(error), (e) => this.notifier.describe(e)),
        );
      },
    });
  }
}
