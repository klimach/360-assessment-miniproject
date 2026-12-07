import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router } from '@angular/router';
import { Auth } from '../../core/auth/auth';
import { TranslatePipe, I18n } from '../../core/i18n/i18n';
import { Notifier } from '../../core/http/notifier';
import { toApiError } from '../../core/http/problem';
import { PreferencesMenu } from '../../core/layout/preferences-menu';
import { Logo } from '../../shared/logo';

const DEMO_USERS = [
  'svitlana@demo.local',
  'olena@demo.local',
  'andrii@demo.local',
  'maria@demo.local',
  'ivan@demo.local',
];

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatChipsModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    TranslatePipe,
    PreferencesMenu,
    Logo,
  ],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);
  private readonly i18n = inject(I18n);

  readonly returnUrl = input<string>();
  readonly expired = input<string>();

  protected readonly demoUsers = DEMO_USERS;
  protected readonly hidePassword = signal(true);
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected useDemo(email: string): void {
    this.form.controls.email.setValue(email);
    this.error.set(null);
  }

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }
    const { email, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);

    this.auth.login(email.trim(), password).subscribe({
      next: () => this.router.navigateByUrl(this.safeReturnUrl()),
      error: (err: unknown) => {
        this.submitting.set(false);
        const apiError = toApiError(err);
        if (apiError.status === 401) this.error.set(this.i18n.t('login.invalid'));
        else if (apiError.status === 429) this.error.set(this.i18n.t('login.tooMany'));
        else this.error.set(this.notifier.describe(apiError));
      },
    });
  }

  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/';
  }
}
