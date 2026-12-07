import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { MyAssignment } from '../../core/api/models';
import { I18n, TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { RelationChip } from '../../shared/relation-chip';
import { EmptyState, LoadError, Loading } from '../../shared/state';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-my-assignments',
  imports: [
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatTableModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    RelationChip,
    StatusBadge,
    EmptyState,
    Loading,
    LoadError,
  ],
  templateUrl: './my-assignments.html',
  styleUrl: './my-assignments.scss',
})
export class MyAssignments {
  protected readonly i18n = inject(I18n);
  private readonly notifier = inject(Notifier);

  protected readonly assignments = httpResource<MyAssignment[]>(() => '/api/my/assignments', {
    defaultValue: [],
  });

  protected readonly columns = ['reviewee', 'relation', 'status', 'action'];

  protected readonly sorted = computed(() =>
    [...this.assignments.value()].sort(
      (a, b) =>
        Number(a.isSubmitted) - Number(b.isSubmitted) ||
        a.revieweeName.localeCompare(b.revieweeName),
    ),
  );
  protected readonly cycleName = computed(() => this.assignments.value()[0]?.cycleName ?? null);
  protected readonly submitted = computed(
    () => this.assignments.value().filter((a) => a.isSubmitted).length,
  );
  protected readonly percent = computed(() => {
    const total = this.assignments.value().length;
    return total ? Math.round((this.submitted() / total) * 100) : 0;
  });
  protected readonly errorMessage = computed(() => {
    const error = this.assignments.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });

  protected initial(name: string): string {
    return name.trim().charAt(0).toUpperCase();
  }
}
