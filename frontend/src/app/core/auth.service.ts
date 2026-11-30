import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { Session } from './models';
import { clearSession, readSession, writeSession } from './session-storage';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly sessionSignal = signal<Session | null>(readSession());

  readonly user = computed(() => this.sessionSignal()?.user ?? null);

  isAuthenticated(): boolean {
    const session = this.sessionSignal();
    return !!session && new Date(session.expiresAt).getTime() > Date.now();
  }

  token(): string | null {
    return this.isAuthenticated() ? (this.sessionSignal()?.accessToken ?? null) : null;
  }

  login(email: string, password: string): Observable<Session> {
    return this.http
      .post<Session>(`${environment.apiUrl}/auth/login`, { email, password })
      .pipe(tap((session) => this.persist(session)));
  }

  register(email: string, password: string, displayName: string): Observable<Session> {
    return this.http
      .post<Session>(`${environment.apiUrl}/auth/register`, { email, password, displayName })
      .pipe(tap((session) => this.persist(session)));
  }

  logout(): void {
    clearSession();
    this.sessionSignal.set(null);
    void this.router.navigate(['/login']);
  }

  private persist(session: Session): void {
    writeSession(session);
    this.sessionSignal.set(session);
  }
}
