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

export type GroupStatus = 'Shown' | 'InsufficientResponses' | 'NotApplicable';
export type ReportGroup = 'self' | 'manager' | 'peer' | 'subordinate';

export interface GroupScore {
  status: GroupStatus;
  average: number | null;
}

export interface CompetencyScore {
  name: string;
  self: GroupScore;
  manager: GroupScore;
  peer: GroupScore;
  subordinate: GroupScore;
  overall: number | null;
}

export interface TextAnswerGroup {
  question: string;
  answers: string[];
}

export interface SelfTextAnswer {
  question: string;
  answer: string;
}

export interface Report {
  cycleName: string;
  revieweeName: string;
  competencies: CompetencyScore[];
  textAnswers: TextAnswerGroup[];
  selfTextAnswers: SelfTextAnswer[];
}

export interface MyReportItem {
  cycleId: number;
  cycleName: string;
}

export interface Employee {
  id: number;
  fullName: string;
  email: string;
  managerId: number | null;
  managerName: string | null;
  isAdmin: boolean;
}

export interface Competency {
  id: number;
  name: string;
}

export interface TemplateListItem {
  id: number;
  name: string;
  questionCount: number;
}

export interface TemplateQuestion {
  id: number;
  order: number;
  type: QuestionType;
  competencyId: number | null;
  competencyName: string | null;
  text: string;
}

export interface TemplateDetails {
  id: number;
  name: string;
  questions: TemplateQuestion[];
}

export type CycleStatus = 'Draft' | 'Active' | 'Closed';

export interface CycleListItem {
  id: number;
  name: string;
  templateName: string;
  status: CycleStatus;
}

export interface CycleDetails {
  id: number;
  name: string;
  templateId: number;
  templateName: string;
  status: CycleStatus;
}

export interface CycleAssignment {
  id: number;
  reviewerName: string;
  revieweeName: string;
  relation: Relation;
  isSubmitted: boolean;
}

export interface CycleAssignments {
  cycleId: number;
  status: CycleStatus;
  progressPercent: number;
  assignments: CycleAssignment[];
}
