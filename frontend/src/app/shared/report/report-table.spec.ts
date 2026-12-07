import { CompetencyScore, Report } from '../../core/api/models';
import { formatScore, visibleGroups } from './report-table';

const na = { status: 'NotApplicable' as const, average: null };
const shown = (average: number) => ({ status: 'Shown' as const, average });

function report(competencies: CompetencyScore[]): Report {
  return { cycleName: 'C', revieweeName: 'R', competencies, textAnswers: [], selfTextAnswers: [] };
}

describe('report table', () => {
  it('hides groups that are NotApplicable for every competency', () => {
    const groups = visibleGroups(
      report([
        {
          name: 'A',
          self: shown(4),
          manager: shown(3),
          peer: { status: 'InsufficientResponses', average: null },
          subordinate: na,
          overall: 3,
        },
      ]),
    );
    expect(groups).toEqual(['self', 'manager', 'peer']);
  });

  it('formats scores with one decimal and dash for missing', () => {
    expect(formatScore(4)).toBe('4.0');
    expect(formatScore(4.25)).toBe('4.3');
    expect(formatScore(null)).toBe('—');
  });
});
