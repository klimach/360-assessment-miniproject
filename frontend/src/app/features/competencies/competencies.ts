import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import {
  FormGroupDirective,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Competency } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { formErrorMessages, serverError } from '../../core/http/form-errors';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';

@Component({
  selector: 'app-competencies',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    TranslatePipe,
    PageHeader,
    EmptyState,
    Loading,
    LoadError,
  ],
  template: `
    <div class="page narrow">
      <app-page-header [title]="'nav.competencies' | t" [subtitle]="'competencies.subtitle' | t" />

      <div class="card form-card">
        <div class="form-card-head">
          <h2>{{ 'competencies.new' | t }}</h2>
          <p>{{ 'competencies.newHint' | t }}</p>
        </div>
        <form class="form-row" [formGroup]="form" #formDir="ngForm" (ngSubmit)="create(formDir)">
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>{{ 'common.name' | t }}</mat-label>
            <input matInput formControlName="name" maxlength="100" />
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
        @if (competencies.isLoading() && !competencies.hasValue()) {
          <app-loading />
        } @else if (errorMessage(); as message) {
          <app-load-error [message]="message" (retry)="competencies.reload()" />
        } @else {
          <ul class="list">
            @for (c of sorted(); track c.id) {
              <li>
                <span class="list-icon"><mat-icon>workspace_premium</mat-icon></span>
                <span class="grow">{{ c.name }}</span>
              </li>
            } @empty {
              <app-empty-state icon="workspace_premium" [title]="'competencies.empty' | t" />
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
  `,
})
export class Competencies {
  private readonly http = inject(HttpClient);
  private readonly notifier = inject(Notifier);

  protected readonly competencies = httpResource<Competency[]>(() => '/api/competencies', {
    defaultValue: [],
  });
  protected readonly sorted = computed(() =>
    [...this.competencies.value()].sort((a, b) => a.name.localeCompare(b.name)),
  );
  protected readonly errorMessage = computed(() => {
    const error = this.competencies.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly server = serverError;

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
  });

  protected create(formDir: FormGroupDirective): void {
    const name = this.form.controls.name.value.trim();
    if (!name) {
      this.form.controls.name.setValue('');
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.http.post<Competency>('/api/competencies', { name }).subscribe({
      next: () => {
        this.saving.set(false);
        formDir.resetForm();
        this.notifier.info('competencies.created');
        this.competencies.reload();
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
