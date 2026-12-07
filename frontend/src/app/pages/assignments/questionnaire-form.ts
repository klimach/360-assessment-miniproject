import { AnswerRequest, QuestionnaireQuestion } from '../../core/api/models';

export const MAX_TEXT_LENGTH = 1000;

export type AnswerValue = number | string;

export interface QuestionSection {
  competency: string | null;
  questions: QuestionnaireQuestion[];
}

export function buildSections(questions: QuestionnaireQuestion[]): QuestionSection[] {
  const sections: QuestionSection[] = [];
  for (const question of [...questions].sort((a, b) => a.order - b.order)) {
    const competency = question.type === 'Rating' ? question.competencyName : null;
    const last = sections.at(-1);
    if (last && last.competency === competency) last.questions.push(question);
    else sections.push({ competency, questions: [question] });
  }
  return sections;
}

export function isAnswered(
  question: QuestionnaireQuestion,
  value: AnswerValue | undefined,
): boolean {
  if (question.type === 'Rating') return typeof value === 'number';
  return typeof value === 'string' && value.trim().length > 0 && value.length <= MAX_TEXT_LENGTH;
}

export function toAnswers(
  questions: QuestionnaireQuestion[],
  values: Record<number, AnswerValue>,
): AnswerRequest[] {
  return questions.map((question) => {
    const value = values[question.id];
    return question.type === 'Rating'
      ? { questionId: question.id, rating: value as number }
      : { questionId: question.id, text: String(value ?? '').trim() };
  });
}
