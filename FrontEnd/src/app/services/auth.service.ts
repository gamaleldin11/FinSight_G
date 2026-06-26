import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { TokenService } from './token.service';

export interface LoginRequest {
  userName: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiration?: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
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

  getProfile() {
  return this.http.get<any>(`${environment.apiUrl}/Account/profile`);
}
}
