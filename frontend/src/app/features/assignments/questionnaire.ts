import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { Questionnaire as QuestionnaireModel, QuestionnaireQuestion } from '../../core/api/models';
import { I18n, TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { ApiError, fieldError, toApiError } from '../../core/http/problem';
import { confirm } from '../../shared/confirm-dialog';
import { RelationChip } from '../../shared/relation-chip';
import { LoadError, Loading } from '../../shared/state';
import {
  AnswerValue,
  MAX_TEXT_LENGTH,
  buildSections,
  isAnswered,
  toAnswers,
} from './questionnaire-form';

@Component({
  selector: 'app-questionnaire',
  imports: [
    MatButtonModule,
    MatButtonToggleModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    RouterLink,
    TranslatePipe,
    RelationChip,
    Loading,
    LoadError,
  ],
  templateUrl: './questionnaire.html',
  styleUrl: './questionnaire.scss',
})
export class Questionnaire {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  protected readonly i18n = inject(I18n);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly maxLength = MAX_TEXT_LENGTH;
  protected readonly ratings = [1, 2, 3, 4, 5];

  protected readonly questionnaire = httpResource<QuestionnaireModel>(
    () => `/api/assignments/${this.id()}`,
  );
  protected readonly values = signal<Record<number, AnswerValue>>({});
  protected readonly submitting = signal(false);
  protected readonly submitError = signal<ApiError | null>(null);

  private readonly questions = computed(() =>
    [...(this.questionnaire.value()?.questions ?? [])].sort((a, b) => a.order - b.order),
  );
  protected readonly sections = computed(() => buildSections(this.questions()));
  protected readonly readOnly = computed(() => !!this.questionnaire.value()?.isSubmitted);
  protected readonly answeredCount = computed(
    () => this.questions().filter((q) => isAnswered(q, this.values()[q.id])).length,
  );
  protected readonly total = computed(() => this.questions().length);
  protected readonly complete = computed(
    () => this.total() > 0 && this.answeredCount() === this.total(),
  );
  protected readonly loadError = computed(() => {
    const error = this.questionnaire.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });
  protected readonly generalErrors = computed(() => {
    const error = this.submitError();
    if (!error) return [];
    const fieldKeys = Object.keys(error.fieldErrors).filter((key) => key !== 'answers');
    const general = error.fieldErrors['answers'] ?? [];
    if (error.status !== 400) return [this.notifier.describe(error)];
    return fieldKeys.length || general.length ? general : [this.notifier.describe(error)];
  });

  protected value(question: QuestionnaireQuestion): AnswerValue | undefined {
    return this.values()[question.id];
  }

  protected text(question: QuestionnaireQuestion): string {
    const value = this.values()[question.id];
    return typeof value === 'string' ? value : '';
  }

  protected setValue(question: QuestionnaireQuestion, value: AnswerValue): void {
    this.values.update((values) => ({ ...values, [question.id]: value }));
  }

  protected answered(question: QuestionnaireQuestion): boolean {
    return isAnswered(question, this.values()[question.id]);
  }

  protected questionError(question: QuestionnaireQuestion): string | null {
    const index = this.questions().indexOf(question);
    const error = this.submitError();
    return (
      fieldError(error, `answers[${index}].rating`) ??
      fieldError(error, `answers[${index}].text`) ??
      fieldError(error, `answers[${index}].questionId`) ??
      fieldError(error, `answers[${index}]`)
    );
  }

  protected questionNumber(question: QuestionnaireQuestion): number {
    return this.questions().indexOf(question) + 1;
  }

  protected submit(): void {
    if (!this.complete() || this.submitting()) return;
    confirm(this.dialog, {
      title: this.i18n.t('questionnaire.confirmTitle'),
      message: this.i18n.t('questionnaire.confirmText'),
      confirm: this.i18n.t('questionnaire.submit'),
    })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.submitting.set(true);
          this.submitError.set(null);
          return this.http.post(`/api/assignments/${this.id()}/submit`, {
            answers: toAnswers(this.questions(), this.values()),
          });
        }),
      )
      .subscribe({
        next: () => {
          this.notifier.info('questionnaire.sent');
          this.router.navigate(['/assignments']);
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.submitError.set(toApiError(error));
        },
      });
  }
}
