import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface DatasetTransaction {
  id: number;
  date: string;
  netCashFlow: number;
  totalRevenue: number;
  totalExpense: number;
}

export interface PaginatedResult {
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  data: DatasetTransaction[];
}

@Injectable({
  providedIn: 'root'
})
export class DatasetService {
  private apiUrl = `${environment.apiUrl}/dataset`;

  constructor(private http: HttpClient) {}

  getTransactions(pageNumber: number = 1, pageSize: number = 100): Observable<PaginatedResult> {
    let params = new HttpParams()
      .set('pageNumber', pageNumber.toString())
      .set('pageSize', pageSize.toString());

    return this.http.get<PaginatedResult>(`${this.apiUrl}/transactions`, { params });
  }

  ingestDataset(): Observable<any> {
    return this.http.post(`${this.apiUrl}/ingest`, {});
  }
}
