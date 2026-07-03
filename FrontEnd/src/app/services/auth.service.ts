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

export interface UserProfile {
  fullName: string;
  email: string;
  userName: string;
  role: string;
  companyName: string;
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


  logout(): void {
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
