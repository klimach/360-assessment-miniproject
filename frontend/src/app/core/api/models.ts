export type Relation = 'Self' | 'Manager' | 'Peer' | 'Subordinate';
export type QuestionType = 'Rating' | 'Text';

export interface MyAssignment {
  id: number;
  cycleName: string;
  revieweeName: string;
  relation: Relation;
  isSubmitted: boolean;
}

export interface QuestionnaireQuestion {
  id: number;
  order: number;
  type: QuestionType;
  competencyName: string | null;
  text: string;
}

export interface Questionnaire {
  id: number;
  revieweeName: string;
  relation: Relation;
  isSubmitted: boolean;
  questions: QuestionnaireQuestion[];
}

export interface AnswerRequest {
  questionId: number;
  rating?: number;
  text?: string;
}
