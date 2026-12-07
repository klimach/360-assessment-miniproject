import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';
import { readStorage, writeStorage } from '../storage';

export type Role = 'Admin' | 'Employee';

export interface Session {
  token: string;
  expiresAt: string;
  role: Role;
  fullName: string;
}

const STORAGE_KEY = 'session';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly session = signal<Session | null>(loadSession());
  readonly isAdmin = computed(() => this.session()?.role === 'Admin');
  readonly fullName = computed(() => this.session()?.fullName ?? '');

  token(): string | null {
    return this.session()?.token ?? null;
  }

  isAuthenticated(now = Date.now()): boolean {
    const session = this.session();
    return !!session && Date.parse(session.expiresAt) > now;
  }

  login(email: string, password: string): Observable<Session> {
    return this.http.post<Session>('/api/auth/login', { email, password }).pipe(
      map(({ token, expiresAt, role, fullName }) => ({ token, expiresAt, role, fullName })),
      tap((session) => this.store(session)),
    );
  }

  clear(): void {
    this.store(null);
  }

  logout(): void {
    this.store(null);
    this.router.navigate(['/login']);
  }

  expire(returnUrl: string): void {
    this.store(null);
    this.router.navigate(['/login'], {
      queryParams: { returnUrl: returnUrl.startsWith('/login') ? null : returnUrl, expired: '1' },
    });
  }

  private store(session: Session | null): void {
    this.session.set(session);
    writeStorage(STORAGE_KEY, session ? JSON.stringify(session) : null);
  }
}

function loadSession(): Session | null {
  const raw = readStorage(STORAGE_KEY);
  if (!raw) return null;
  try {
    const session = JSON.parse(raw) as Session;
    return session.token && session.expiresAt ? session : null;
  } catch {
    return null;
  }
}
