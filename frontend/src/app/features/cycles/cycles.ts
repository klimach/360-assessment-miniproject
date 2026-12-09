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
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { CycleDetails, CycleListItem, TemplateListItem } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { formErrorMessages, serverError } from '../../core/http/form-errors';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { CycleStatusBadge } from '../../shared/cycle-status';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';
import { CycleActions } from './cycle-actions';

@Component({
  selector: 'app-cycles',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    MatTableModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    CycleStatusBadge,
    EmptyState,
    Loading,
    LoadError,
  ],
  templateUrl: './cycles.html',
  styleUrl: '../../shared/styles/admin.scss',
  styles: `
    .name-link {
      color: inherit;
      font: var(--mat-sys-title-small);
      text-decoration: none;
    }
    .name-link:hover {
      color: var(--mat-sys-primary);
    }
    .row-actions {
      text-align: right;
      white-space: nowrap;
    }
    .compact {
      display: none;
    }
    @media (max-width: 599px) {
      .mat-column-template {
        display: none;
      }
      .wide {
        display: none;
      }
      .compact {
        display: inline-flex;
      }
    }
  `,
})
export class Cycles {
  private readonly http = inject(HttpClient);
  private readonly notifier = inject(Notifier);
  private readonly actions = inject(CycleActions);

  protected readonly cycles = httpResource<CycleListItem[]>(() => '/api/cycles', {
    defaultValue: [],
  });
  protected readonly templates = httpResource<TemplateListItem[]>(() => '/api/templates', {
    defaultValue: [],
  });
  protected readonly columns = ['name', 'template', 'status', 'actions'];
  protected readonly sorted = computed(() => [...this.cycles.value()].sort((a, b) => b.id - a.id));
  protected readonly errorMessage = computed(() => {
    const error = this.cycles.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });

  protected readonly saving = signal(false);
  protected readonly busyId = signal<number | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly server = serverError;

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    templateId: [null as number | null, Validators.required],
  });

  protected create(formDir: FormGroupDirective): void {
    const name = this.form.controls.name.value.trim();
    if (!name) this.form.controls.name.setValue('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.http
      .post<CycleDetails>('/api/cycles', { name, templateId: this.form.controls.templateId.value })
      .subscribe({
        next: () => {
          this.saving.set(false);
          formDir.resetForm();
          this.notifier.info('cycles.created');
          this.cycles.reload();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(
            formErrorMessages(this.form, toApiError(error), (e) => this.notifier.describe(e)),
          );
        },
      });
  }

  protected start(cycle: CycleListItem): void {
    this.run(cycle, this.actions.start(cycle), 'cycles.started');
  }

  protected close(cycle: CycleListItem): void {
    this.run(cycle, this.actions.close(cycle), 'cycles.closed');
  }

  private run(
    cycle: CycleListItem,
    action: ReturnType<CycleActions['start']>,
    success: 'cycles.started' | 'cycles.closed',
  ): void {
    this.busyId.set(cycle.id);
    action.subscribe({
      next: () => {
        this.notifier.info(success);
        this.cycles.reload();
      },
      error: (error: unknown) => {
        this.busyId.set(null);
        this.notifier.error(error);
      },
      complete: () => this.busyId.set(null),
    });
  }
}
