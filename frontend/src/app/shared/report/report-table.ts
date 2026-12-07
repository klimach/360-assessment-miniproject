import { CompetencyScore, GroupScore, Report, ReportGroup } from '../../core/api/models';

export const REPORT_GROUPS: ReportGroup[] = ['self', 'manager', 'peer', 'subordinate'];

export function visibleGroups(report: Report): ReportGroup[] {
  return REPORT_GROUPS.filter((group) =>
    report.competencies.some((competency) => competency[group].status !== 'NotApplicable'),
  );
}

export function score(competency: CompetencyScore, group: ReportGroup): GroupScore {
  return competency[group];
}

export function formatScore(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : value.toFixed(1);
}
