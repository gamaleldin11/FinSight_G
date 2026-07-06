import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { TokenService } from './token.service';
import { JwtHelperService } from '@auth0/angular-jwt';

export interface LoginRequest {
  userName: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiration?: string;
}

export interface GoogleLoginResponse {
  isNewUser: boolean;
  // When existing user:
  token?: string;
  expiresAt?: string;
  role?: string;
  // When new user:
  email?: string;
  name?: string;
  idToken?: string;
}

export interface UserProfile {
  fullName: string;
  email: string;
  userName: string;
  role: string;
  companyName: string;
  hasCompany: boolean;
  cashBalance: number;
  cashThreshold: number;
}

export interface UpdateCashThresholdRequest {
  cashThreshold: number;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {

  private jwtHelper = new JwtHelperService();

  constructor(private http: HttpClient, private tokenService: TokenService) {}

  // ─────────────────────────────────────────────
  // Traditional login / register
  // ─────────────────────────────────────────────

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/Account/Login`, request)
      .pipe(
        tap((response) => {
          this.tokenService.setToken(response.token);
        })
      );
  }

  register(request: any): Observable<any> {
    return this.http.post(`${environment.apiUrl}/Account/Register`, request);
  }

  // ─────────────────────────────────────────────
  // Google OAuth
  // ─────────────────────────────────────────────

  /**
   * Sends a Google id_token to the backend for validation.
   * Returns isNewUser: true for new users (frontend should redirect to /google-register).
   * Returns token + role for existing users.
   */
  googleLogin(idToken: string): Observable<GoogleLoginResponse> {
    return this.http
      .post<GoogleLoginResponse>(`${environment.apiUrl}/Account/google-login`, { idToken })
      .pipe(
        tap((response) => {
          if (!response.isNewUser && response.token) {
            this.tokenService.setToken(response.token);
          }
        })
      );
  }

  /**
   * Completes Google registration for a new user by choosing a role (Owner / Accountant).
   * Admin role is blocked on both frontend and backend.
   */
  googleRegister(idToken: string, role: string): Observable<any> {
    return this.http
      .post<any>(`${environment.apiUrl}/Account/google-register`, { idToken, role })
      .pipe(
        tap((response) => {
          if (response.token) {
            this.tokenService.setToken(response.token);
          }
        })
      );
  }

  // ─────────────────────────────────────────────
  // Session management
  // ─────────────────────────────────────────────

  logout(): void {
    // Clear the HTTP-only cookie server-side
    this.http.post(`${environment.apiUrl}/Account/logout`, {}).subscribe({
      error: () => {} // silently ignore errors on logout
    });
    // Also clear the localStorage token
    this.tokenService.removeToken();
  }

  get token(): string | null {
    return this.tokenService.getToken();
  }

  get isAuthenticated(): boolean {
    return this.tokenService.isAuthenticated();
  }

  getProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${environment.apiUrl}/Account/profile`);
  }

  updateCashThreshold(cashThreshold: number): Observable<{ message: string; cashThreshold: number }> {
    const body: UpdateCashThresholdRequest = { cashThreshold };
    return this.http.put<{ message: string; cashThreshold: number }>(`${environment.apiUrl}/Account/company/cash-threshold`, body);
  }

  getRole(): string {
    const token = this.tokenService.getToken();
    if (!token) {
      return '';
    }
    const decoded = this.jwtHelper.decodeToken(token);
    console.log('Decoded JWT:', decoded);
    return decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || '';
  }
}
