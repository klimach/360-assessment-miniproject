import { HttpClient } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Employee } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { formErrorMessages, serverError } from '../../core/http/form-errors';
import { toApiError } from '../../core/http/problem';

export interface EmployeeDialogData {
  employee: Employee | null;
  employees: Employee[];
}

const MIN_PASSWORD = 8;

@Component({
  selector: 'app-employee-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    TranslatePipe,
  ],
  template: `
    <h2 mat-dialog-title>
      {{ (employee ? 'employees.editTitle' : 'employees.createTitle') | t }}
    </h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content>
        @for (message of errors(); track message) {
          <div class="banner error" role="alert">
            <mat-icon>error</mat-icon><span>{{ message }}</span>
          </div>
        }
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>{{ 'employees.fullName' | t }}</mat-label>
          <input matInput formControlName="fullName" maxlength="200" cdkFocusInitial />
          @if (form.controls.fullName.hasError('required')) {
            <mat-error>{{ 'form.required' | t }}</mat-error>
          } @else if (server(form.controls.fullName); as message) {
            <mat-error>{{ message }}</mat-error>
          }
        </mat-form-field>

        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>{{ 'login.email' | t }}</mat-label>
          <input matInput type="email" formControlName="email" maxlength="200" />
          @if (form.controls.email.hasError('required')) {
            <mat-error>{{ 'form.required' | t }}</mat-error>
          } @else if (form.controls.email.hasError('email')) {
            <mat-error>{{ 'login.emailInvalid' | t }}</mat-error>
          } @else if (server(form.controls.email); as message) {
            <mat-error>{{ message }}</mat-error>
          }
        </mat-form-field>

        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>{{ 'login.password' | t }}</mat-label>
          <input matInput type="password" formControlName="password" autocomplete="new-password" />
          <mat-hint>
            {{
              (employee ? 'employees.passwordKeep' : 'employees.passwordHint')
                | t: { min: minPassword }
            }}
          </mat-hint>
          @if (form.controls.password.hasError('required')) {
            <mat-error>{{ 'form.required' | t }}</mat-error>
          } @else if (form.controls.password.hasError('minlength')) {
            <mat-error>{{ 'employees.passwordHint' | t: { min: minPassword } }}</mat-error>
          } @else if (server(form.controls.password); as message) {
            <mat-error>{{ message }}</mat-error>
          }
        </mat-form-field>

        @if (!employee?.isAdmin) {
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>{{ 'employees.manager' | t }}</mat-label>
            <mat-select formControlName="managerId">
              <mat-option [value]="null">{{ 'employees.noManager' | t }}</mat-option>
              @for (candidate of managers(); track candidate.id) {
                <mat-option [value]="candidate.id">{{ candidate.fullName }}</mat-option>
              }
            </mat-select>
            @if (server(form.controls.managerId); as message) {
              <mat-error>{{ message }}</mat-error>
            }
          </mat-form-field>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | t }}</button>
        <button mat-flat-button type="submit" [disabled]="saving()">
          {{ (employee ? 'common.save' : 'common.create') | t }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    mat-dialog-content {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding-top: 8px !important;
    }
  `,
})
export class EmployeeDialog {
  private readonly http = inject(HttpClient);
  private readonly notifier = inject(Notifier);
  private readonly ref = inject(MatDialogRef<EmployeeDialog, Employee>);
  private readonly data = inject<EmployeeDialogData>(MAT_DIALOG_DATA);

  protected readonly employee = this.data.employee;
  protected readonly minPassword = MIN_PASSWORD;
  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly server = serverError;

  protected readonly managers = computed(() =>
    this.data.employees.filter((e) => !e.isAdmin && e.id !== this.employee?.id),
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: [this.employee?.fullName ?? '', [Validators.required, Validators.maxLength(200)]],
    email: [this.employee?.email ?? '', [Validators.required, Validators.email]],
    password: [
      '',
      this.employee
        ? [Validators.minLength(MIN_PASSWORD)]
        : [Validators.required, Validators.minLength(MIN_PASSWORD)],
    ],
    managerId: [this.employee?.managerId ?? (null as number | null)],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { fullName, email, password, managerId } = this.form.getRawValue();
    const body = {
      fullName: fullName.trim(),
      email: email.trim(),
      password: password || null,
      managerId,
    };
    this.saving.set(true);
    this.errors.set([]);

    const request = this.employee
      ? this.http.put<Employee>(`/api/employees/${this.employee.id}`, body)
      : this.http.post<Employee>('/api/employees', body);

    request.subscribe({
      next: (employee) => this.ref.close(employee),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(
          formErrorMessages(this.form, toApiError(error), (e) => this.notifier.describe(e)),
        );
      },
    });
  }
}
