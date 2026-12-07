import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Report, ReportGroup } from '../../core/api/models';
import { Key, TranslatePipe } from '../../core/i18n/i18n';
import { EmptyState } from '../state';
import { ReportChart } from './report-chart';
import { formatScore, score, visibleGroups } from './report-table';

@Component({
  selector: 'app-report-view',
  imports: [MatIconModule, MatTooltipModule, TranslatePipe, ReportChart, EmptyState],
  templateUrl: './report-view.html',
  styleUrl: './report-view.scss',
})
export class ReportView {
  readonly report = input.required<Report>();
  readonly selfAnswersTitle = input<Key>('report.yourAnswers');

  protected readonly groups = computed(() => visibleGroups(this.report()));
  protected readonly hasScores = computed(() =>
    this.report().competencies.some(
      (c) => c.overall !== null || this.groups().some((g) => c[g].average !== null),
    ),
  );
  protected readonly score = score;
  protected readonly format = formatScore;

  protected percent(value: number | null): number {
    return value === null ? 0 : (value / 5) * 100;
  }

  protected groupKey(group: ReportGroup): Key {
    return `report.group.${group}`;
  }
}
