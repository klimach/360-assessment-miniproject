import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { CycleAssignments, CycleDetails as CycleModel, Employee } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { CycleStatusBadge } from '../../shared/cycle-status';
import { PageHeader } from '../../shared/page-header';
import { RelationChip } from '../../shared/relation-chip';
import { EmptyState, LoadError, Loading } from '../../shared/state';
import { StatusBadge } from '../../shared/status-badge';
import { CycleActions } from './cycle-actions';

interface Participant {
  name: string;
  employeeId: number | null;
  submitted: number;
  total: number;
}

@Component({
  selector: 'app-cycle-details',
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressBarModule,
    MatSelectModule,
    MatTableModule,
    RouterLink,
    TranslatePipe,
    PageHeader,
    CycleStatusBadge,
    RelationChip,
    StatusBadge,
    EmptyState,
    Loading,
    LoadError,
  ],
  templateUrl: './cycle-details.html',
  styleUrl: './cycle-details.scss',
})
export class CycleDetails {
  private readonly notifier = inject(Notifier);
  private readonly actions = inject(CycleActions);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly cycle = httpResource<CycleModel>(() => `/api/cycles/${this.id()}`);
  protected readonly matrix = httpResource<CycleAssignments>(
    () => `/api/cycles/${this.id()}/assignments`,
  );
  protected readonly employees = httpResource<Employee[]>(() => '/api/employees', {
    defaultValue: [],
  });

  protected readonly reviewee = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly columns = ['reviewer', 'reviewee', 'relation', 'status'];

  protected readonly assignments = computed(() => this.matrix.value()?.assignments ?? []);
  protected readonly submittedCount = computed(
    () => this.assignments().filter((a) => a.isSubmitted).length,
  );
  protected readonly filtered = computed(() => {
    const reviewee = this.reviewee();
    return this.assignments()
      .filter((a) => !reviewee || a.revieweeName === reviewee)
      .sort(
        (a, b) =>
          a.revieweeName.localeCompare(b.revieweeName) ||
          a.relation.localeCompare(b.relation) ||
          a.reviewerName.localeCompare(b.reviewerName),
      );
  });
  protected readonly participants = computed<Participant[]>(() => {
    const ids = new Map(this.employees.value().map((e) => [e.fullName, e.id]));
    const byName = new Map<string, Participant>();
    for (const a of this.assignments()) {
      const participant = byName.get(a.revieweeName) ?? {
        name: a.revieweeName,
        employeeId: ids.get(a.revieweeName) ?? null,
        submitted: 0,
        total: 0,
      };
      participant.total++;
      if (a.isSubmitted) participant.submitted++;
      byName.set(a.revieweeName, participant);
    }
    return [...byName.values()].sort((a, b) => a.name.localeCompare(b.name));
  });
  protected readonly errorMessage = computed(() => {
    const error = this.cycle.error() ?? this.matrix.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });

  protected start(cycle: CycleModel): void {
    this.run(this.actions.start(cycle), 'cycles.started');
  }

  protected close(cycle: CycleModel): void {
    this.run(this.actions.close(cycle), 'cycles.closed');
  }

  protected reload(): void {
    this.cycle.reload();
    this.matrix.reload();
  }

  private run(
    action: ReturnType<CycleActions['start']>,
    success: 'cycles.started' | 'cycles.closed',
  ): void {
    this.busy.set(true);
    action.subscribe({
      next: () => {
        this.notifier.info(success);
        this.reload();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.notifier.error(error);
      },
      complete: () => this.busy.set(false),
    });
  }
}
