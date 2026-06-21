import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ForecastSummary {
  forecastDate: string;
  cash30Days: number;
  cash60Days: number;
  cash90Days: number;
  revenue30Days: number;
  expense30Days: number;
  riskLevel: string;
  aiExplanation: string;
}

@Injectable({
  providedIn: 'root'
})
export class ForecastService {
  constructor(private http: HttpClient) {}

  getLatestForecast(): Observable<ForecastSummary> {
    return this.http.get<ForecastSummary>(`${environment.apiUrl}/Forecast/latest`);
  }

  generateForecast(): Observable<ForecastSummary> {
    return this.http.post<ForecastSummary>(`${environment.apiUrl}/Forecast/generate`, null);
  }
}
