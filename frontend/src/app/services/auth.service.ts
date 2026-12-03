import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, shareReplay, tap, throwError, timeout } from 'rxjs';
import { environment } from '../../environments/environment';
import { errorMessage } from './error-message';
import { UserRole } from '../models/taskflow.models';

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  userId: number;
  displayName: string;
  email: string;
  roles: string[];
}

export interface UserClaims { userId: number; displayName: string; email: string; roles: string[]; }

export interface PasswordResetStartResponse {
  message: string;
  developmentOtp?: string | null;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiBaseUrl}/auth`;
  private readonly claimsKey = 'taskflow.user-claims';
  private readonly session = signal<AuthResponse | null>(null);
  readonly isReady = signal(false);
  readonly currentUser = computed<UserClaims | null>(() => {
    const session = this.session();
    return session ? { userId: session.userId, displayName: session.displayName, email: session.email, roles: session.roles } : null;
  });
  readonly primaryRole = computed(() => this.session()?.roles[0] ?? UserRole.Member);
  get accessToken(): string | null { return this.session()?.accessToken ?? null; }

  constructor() {
    if (this.readClaims()) this.refreshSession().subscribe({ error: () => { this.clearSession(); this.isReady.set(true); } });
    else this.isReady.set(true);

    if (typeof window !== 'undefined') window.setInterval(() => this.refreshIfNeeded(), 30_000);
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, { email, password }, { withCredentials: true }).pipe(tap(response => this.setSession(response)));
  }

  register(displayName: string, email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/register`, { displayName, email, password }, { withCredentials: true }).pipe(tap(response => this.setSession(response)));
  }

  updateProfile(request: { displayName: string; currentPassword?: string; newPassword?: string }): Observable<AuthResponse> {
    return this.http.put<AuthResponse>(`${this.apiUrl}/me`, request, { withCredentials: true }).pipe(tap(response => this.setSession(response)));
  }

  requestPasswordReset(email: string): Observable<PasswordResetStartResponse> {
    return this.http.post<PasswordResetStartResponse>(`${this.apiUrl}/forgot-password`, { email });
  }

  resetPassword(email: string, otp: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/reset-password`, { email, otp, newPassword });
  }

  verifyPasswordResetOtp(email: string, otp: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/verify-reset-otp`, { email, otp });
  }

  logout(): void {
    this.http.post<void>(`${this.apiUrl}/logout`, {}, { withCredentials: true }).subscribe({ error: () => undefined });
    this.clearSession();
  }

  static errorMessage = errorMessage;

  private setSession(response: AuthResponse): void {
    this.session.set(response);
    const claims: UserClaims = { userId: response.userId, displayName: response.displayName, email: response.email, roles: response.roles };
    localStorage.setItem(this.claimsKey, JSON.stringify(claims));
    this.isReady.set(true);
  }

  private refreshIfNeeded(): void {
    const session = this.session();
    if (session && new Date(session.expiresAt).getTime() <= Date.now() + 120_000)
      this.refreshSession().subscribe({ error: () => undefined });
  }

  refreshSession(): Observable<AuthResponse> {
    if (this.refreshRequest) return this.refreshRequest;
    let request: Observable<AuthResponse>;
    request = this.http.post<AuthResponse>(`${this.apiUrl}/refresh`, {}, { withCredentials: true }).pipe(
      timeout({ first: 10_000 }),
      tap(response => this.setSession(response)),
      catchError(error => {
        const currentSession = this.session();
        if (!currentSession || new Date(currentSession.expiresAt).getTime() <= Date.now()) this.clearSession();
        return throwError(() => error);
      }),
      finalize(() => { if (this.refreshRequest === request) this.refreshRequest = null; this.isReady.set(true); }),
      shareReplay({ bufferSize: 1, refCount: false })
    );
    this.refreshRequest = request;
    return request;
  }

  private refreshRequest: Observable<AuthResponse> | null = null;

  private clearSession(): void {
    localStorage.removeItem(this.claimsKey);
    this.session.set(null);
  }

  private readClaims(): UserClaims | null {
    try {
      const value = localStorage.getItem(this.claimsKey);
      if (!value) return null;
      const claims = JSON.parse(value) as UserClaims;
      return Number.isInteger(claims.userId) && Array.isArray(claims.roles) ? claims : null;
    } catch {
      return null;
    }
  }
}

