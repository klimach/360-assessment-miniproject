import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormGroupDirective,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import {
  Competency,
  QuestionType,
  TemplateDetails as TemplateModel,
  TemplateQuestion,
} from '../../core/api/models';
import { I18n, TranslatePipe } from '../../core/i18n/i18n';
import { formErrorMessages, serverError } from '../../core/http/form-errors';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { confirm } from '../../shared/confirm-dialog';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-template-details',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    MatTooltipModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    StatusBadge,
    EmptyState,
    Loading,
    LoadError,
  ],
  templateUrl: './template-details.html',
  styleUrl: '../../shared/styles/admin.scss',
  styles: `
    .narrow {
      max-width: 860px;
    }
    .back {
      margin: -8px 0 8px -12px;
    }
    .question-form {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding: 20px;
    }
    .question-form h2,
    .questions-title {
      margin: 0 0 8px;
      font: var(--mat-sys-title-medium);
    }
    .questions-title {
      padding: 20px 20px 4px;
    }
    .row {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      align-items: flex-start;
    }
    .row mat-form-field {
      flex: 1;
      min-width: 220px;
    }
    .type-toggle {
      align-self: flex-start;
      margin-bottom: 8px;
    }
    .submit {
      align-self: flex-end;
    }
    .order {
      display: grid;
      place-items: center;
      flex: none;
      width: 28px;
      height: 28px;
      border-radius: 50%;
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-label-medium);
    }
    .meta {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
      margin-top: 6px;
    }
    .question-card {
      margin-top: 16px;
    }
  `,
})
export class TemplateDetails {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly i18n = inject(I18n);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly template = httpResource<TemplateModel>(() => `/api/templates/${this.id()}`);
  protected readonly competencies = httpResource<Competency[]>(() => '/api/competencies', {
    defaultValue: [],
  });

  protected readonly questions = computed(() =>
    [...(this.template.value()?.questions ?? [])].sort((a, b) => a.order - b.order),
  );
  protected readonly sortedCompetencies = computed(() =>
    [...this.competencies.value()].sort((a, b) => a.name.localeCompare(b.name)),
  );
  protected readonly errorMessage = computed(() => {
    const error = this.template.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });

  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly server = serverError;

  protected readonly form = inject(NonNullableFormBuilder).group({
    type: ['Rating' as QuestionType, Validators.required],
    text: ['', [Validators.required, Validators.maxLength(500)]],
    competencyId: [null as number | null, Validators.required],
  });
  protected readonly type = toSignal(this.form.controls.type.valueChanges, {
    initialValue: this.form.controls.type.value,
  });

  constructor() {
    this.form.controls.type.valueChanges.subscribe((type) => {
      const competency = this.form.controls.competencyId;
      if (type === 'Rating') {
        competency.setValidators(Validators.required);
      } else {
        competency.clearValidators();
        competency.setValue(null);
      }
      competency.updateValueAndValidity();
    });
  }

  protected add(formDir: FormGroupDirective): void {
    const text = this.form.controls.text.value.trim();
    if (!text) this.form.controls.text.setValue('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { type, competencyId } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.http
      .post<TemplateQuestion>(`/api/templates/${this.id()}/questions`, {
        type,
        text,
        competencyId: type === 'Rating' ? competencyId : null,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          formDir.resetForm({
            type,
            text: '',
            competencyId: type === 'Rating' ? competencyId : null,
          });
          this.notifier.info('templates.questionAdded');
          this.template.reload();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(
            formErrorMessages(this.form, toApiError(error), (e) => this.notifier.describe(e)),
          );
        },
      });
  }

  protected remove(question: TemplateQuestion): void {
    confirm(this.dialog, {
      title: this.i18n.t('templates.deleteTitle'),
      message: question.text,
      confirm: this.i18n.t('common.delete'),
      danger: true,
    })
      .pipe(
        filter(Boolean),
        switchMap(() => this.http.delete(`/api/templates/${this.id()}/questions/${question.id}`)),
      )
      .subscribe({
        next: () => {
          this.notifier.info('templates.questionDeleted');
          this.template.reload();
        },
        error: (error: unknown) => this.notifier.error(error),
      });
  }
}
