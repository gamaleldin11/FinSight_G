import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Accountant {
  id: string;
  fullName: string;
  email: string;
  userName: string;
}

/**
 * Owner-only management of the accountants attached to the Owner's company.
 * Talks to the backend TeamController (api/team/*).
 */
@Injectable({ providedIn: 'root' })
export class TeamService {
  private baseUrl = `${environment.apiUrl}/team/accountants`;

  constructor(private http: HttpClient) {}

  getAccountants(): Observable<Accountant[]> {
    return this.http.get<Accountant[]>(this.baseUrl);
  }

  provisionAccountant(data: { fullName: string; email: string; password: string }): Observable<Accountant> {
    return this.http.post<Accountant>(this.baseUrl, data);
  }

  inviteAccountant(email: string): Observable<Accountant> {
    return this.http.post<Accountant>(`${this.baseUrl}/invite`, { email });
  }

  removeAccountant(id: string): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.baseUrl}/${id}`);
  }
}
