import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class CompanyService {

  private baseUrl = 'https://localhost:7124/api/companies'; // change port if needed

  constructor(private http: HttpClient) { }

  // GET ALL
  getCompanies(page: number, pageSize: number): Observable<any> {
  return this.http.get<any>(
    `${this.baseUrl}?page=${page}&pageSize=${pageSize}`
  );
}

  // GET BY ID
  getCompanyById(id: number): Observable<any> {
    return this.http.get(`${this.baseUrl}/${id}`);
  }

  // CREATE
  createCompany(data: any): Observable<any> {
    return this.http.post(this.baseUrl, data);
  }

  // UPDATE
  updateCompany(id: number, data: any): Observable<any> {
    return this.http.put(`${this.baseUrl}/${id}`, data);
  }

  // DELETE (soft delete in backend)
  deleteCompany(id: number): Observable<any> {
    return this.http.delete(`${this.baseUrl}/${id}`);
  }
}