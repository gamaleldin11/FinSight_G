import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class UserService {

  private baseUrl = `${environment.apiUrl}/users`;

  constructor(private http: HttpClient) { }

  // =============================
  // GET USERS (PAGINATED)
  // =============================
  getUsers(page: number, pageSize: number) {
  return this.http.get<any>(
    `${this.baseUrl}?page=${page}&pageSize=${pageSize}`
  );
}

  // =============================
  // GET USER BY ID
  // =============================
  getUserById(id: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/${id}`);
  }

  // =============================
  // CREATE USER
  // =============================
  createUser(user: any): Observable<any> {
    return this.http.post(this.baseUrl, user);
  }

  // =============================
  // UPDATE USER
  // =============================
  updateUser(id: string, user: any): Observable<any> {
    return this.http.put(`${this.baseUrl}/${id}`, user);
  }

  // =============================
  // DELETE USER
  // =============================
  deleteUser(id: string): Observable<any> {
    return this.http.delete(`${this.baseUrl}/${id}`);
  }
}