import { QuestionnaireQuestion } from '../../core/api/models';
import { buildSections, isAnswered, toAnswers } from './questionnaire-form';

const rating = (id: number, order: number, competencyName: string): QuestionnaireQuestion => ({
  id,
  order,
  type: 'Rating',
  competencyName,
  text: `Q${id}`,
});
const text = (id: number, order: number): QuestionnaireQuestion => ({
  id,
  order,
  type: 'Text',
  competencyName: null,
  text: `T${id}`,
});

describe('questionnaire form', () => {
  it('groups consecutive questions by competency in order', () => {
    const sections = buildSections([
      text(5, 4),
      rating(2, 2, 'A'),
      rating(1, 1, 'A'),
      rating(3, 3, 'B'),
    ]);

    expect(sections.map((s) => [s.competency, s.questions.map((q) => q.id)])).toEqual([
      ['A', [1, 2]],
      ['B', [3]],
      [null, [5]],
    ]);
  });

  it('requires a rating or non-blank text within the limit', () => {
    expect(isAnswered(rating(1, 1, 'A'), undefined)).toBe(false);
    expect(isAnswered(rating(1, 1, 'A'), 3)).toBe(true);
    expect(isAnswered(text(2, 2), '   ')).toBe(false);
    expect(isAnswered(text(2, 2), 'ok')).toBe(true);
    expect(isAnswered(text(2, 2), 'x'.repeat(1001))).toBe(false);
  });

  it('builds request in question order with trimmed text', () => {
    const questions = [rating(1, 1, 'A'), text(2, 2)];
    expect(toAnswers(questions, { 1: 4, 2: '  good  ' })).toEqual([
      { questionId: 1, rating: 4 },
      { questionId: 2, text: 'good' },
    ]);
  });
});
