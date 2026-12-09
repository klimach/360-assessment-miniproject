import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Employee } from '../../core/api/models';
import { I18n, TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PageHeader } from '../../shared/page-header';
import { EmptyState, LoadError, Loading } from '../../shared/state';
import { StatusBadge } from '../../shared/status-badge';
import { EmployeeDialog, EmployeeDialogData } from './employee-dialog';

@Component({
  selector: 'app-employees',
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatTableModule,
    MatTooltipModule,
    TranslatePipe,
    PageHeader,
    StatusBadge,
    EmptyState,
    Loading,
    LoadError,
  ],
  template: `
    <div class="page">
      <app-page-header [title]="'nav.employees' | t" [subtitle]="'employees.subtitle' | t">
        <button mat-flat-button (click)="open(null)" [disabled]="!employees.hasValue()">
          <mat-icon>person_add</mat-icon>
          {{ 'employees.add' | t }}
        </button>
      </app-page-header>

      @if (employees.isLoading() && !employees.hasValue()) {
        <app-loading />
      } @else if (errorMessage(); as message) {
        <app-load-error [message]="message" (retry)="employees.reload()" />
      } @else {
        <div class="card">
          <div class="toolbar">
            <mat-form-field appearance="outline" subscriptSizing="dynamic" class="search">
              <mat-icon matPrefix>search</mat-icon>
              <input
                matInput
                [placeholder]="'common.search' | t"
                [value]="query()"
                (input)="query.set($any($event.target).value)"
              />
            </mat-form-field>
            <span class="count">{{ 'employees.count' | t: { count: filtered().length } }}</span>
          </div>
          <div class="table-scroll">
            <table mat-table [dataSource]="filtered()">
              <ng-container matColumnDef="name">
                <th mat-header-cell *matHeaderCellDef>{{ 'employees.fullName' | t }}</th>
                <td mat-cell *matCellDef="let e">
                  <div class="person">
                    <span class="avatar" [class.admin]="e.isAdmin">{{ e.fullName.charAt(0) }}</span>
                    <div>
                      <div class="name">{{ e.fullName }}</div>
                      <div class="email">{{ e.email }}</div>
                    </div>
                  </div>
                </td>
              </ng-container>
              <ng-container matColumnDef="manager">
                <th mat-header-cell *matHeaderCellDef>{{ 'employees.manager' | t }}</th>
                <td mat-cell *matCellDef="let e">{{ e.managerName ?? '—' }}</td>
              </ng-container>
              <ng-container matColumnDef="role">
                <th mat-header-cell *matHeaderCellDef>{{ 'employees.role' | t }}</th>
                <td mat-cell *matCellDef="let e">
                  <app-status-badge [tone]="e.isAdmin ? 'info' : 'neutral'">
                    {{ (e.isAdmin ? 'role.Admin' : 'role.Employee') | t }}
                  </app-status-badge>
                </td>
              </ng-container>
              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef></th>
                <td mat-cell *matCellDef="let e" class="actions">
                  <button
                    mat-icon-button
                    (click)="open(e)"
                    [matTooltip]="'common.edit' | t"
                    [attr.aria-label]="'common.edit' | t"
                  >
                    <mat-icon>edit</mat-icon>
                  </button>
                </td>
              </ng-container>
              <tr mat-header-row *matHeaderRowDef="columns"></tr>
              <tr mat-row *matRowDef="let row; columns: columns"></tr>
            </table>
          </div>
          @if (!filtered().length) {
            <app-empty-state icon="person_search" [title]="'common.nothingFound' | t" />
          }
        </div>
      }
    </div>
  `,
  styleUrl: '../../shared/styles/admin.scss',
})
export class Employees {
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly i18n = inject(I18n);

  protected readonly employees = httpResource<Employee[]>(() => '/api/employees', {
    defaultValue: [],
  });
  protected readonly columns = ['name', 'manager', 'role', 'actions'];
  protected readonly query = signal('');

  protected readonly filtered = computed(() => {
    const query = this.query().trim().toLowerCase();
    return [...this.employees.value()]
      .sort((a, b) => a.fullName.localeCompare(b.fullName))
      .filter(
        (e) =>
          !query ||
          e.fullName.toLowerCase().includes(query) ||
          e.email.toLowerCase().includes(query),
      );
  });
  protected readonly errorMessage = computed(() => {
    const error = this.employees.error();
    return error ? this.notifier.describe(toApiError(error)) : null;
  });

  protected open(employee: Employee | null): void {
    const data: EmployeeDialogData = { employee, employees: this.employees.value() };
    this.dialog
      .open(EmployeeDialog, { data, width: '480px', maxWidth: '92vw' })
      .afterClosed()
      .subscribe((saved) => {
        if (!saved) return;
        this.notifier.info(employee ? 'employees.saved' : 'employees.created');
        this.employees.reload();
      });
  }
}
