import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { Alert, AlertSeverity } from '../Models/alert.model';
import { environment } from '../../environments/environment';

interface AlertApiResponse {
  id: number;
  message: string;
  severity: string;       // "Critical" | "Warning" | "Info"
  recommendation?: string;
  isRead: boolean;
  createdAt: string;
  detectedAgo: string;
}

@Injectable({
  providedIn: 'root'
})
export class AlertService {
  private readonly apiUrl = `${environment.apiUrl}/alerts`;


  constructor(private http: HttpClient) { }

  getAllAlerts(): Observable<Alert[]> {
    return this.http.get<AlertApiResponse[]>(this.apiUrl).pipe(
      map(alerts => alerts.map(a => this.mapAlert(a)))
    );
  }

  getUnreadAlerts(): Observable<Alert[]> {
    return this.http.get<AlertApiResponse[]>(`${this.apiUrl}/unread`).pipe(
      map(alerts => alerts.map(a => this.mapAlert(a)))
    );
  }

  markAsRead(alertId: number): Observable<any> {
    return this.http.put(`${this.apiUrl}/${alertId}/read`, {});
  }

  applyRecommendation(alertId: number): Observable<any> {
    return this.http.post(`${this.apiUrl}/${alertId}/apply-recommendation`, {});
  }

  sendAlertEmail(alertId: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/${alertId}/send-email`, {});
  }

  private mapAlert(apiAlert: AlertApiResponse): Alert {
    return {
      id: apiAlert.id,
      //title: this.buildTitle(apiAlert.severity),
      message: apiAlert.message,
      severity: this.normalizeSeverity(apiAlert.severity),
      recommendation: apiAlert.recommendation,
      isRead: apiAlert.isRead,
      createdAt: apiAlert.createdAt,
      detectedAgo: apiAlert.detectedAgo
    };
  }

  private normalizeSeverity(severity: string): AlertSeverity {
    const value = severity?.toLowerCase()?.trim();

    if (value === 'critical') return 'critical';
    if (value === 'warning') return 'warning';
    return 'info';
  }

  private buildTitle(severity: string): string {
    switch (severity?.toLowerCase()) {
      case 'critical':
        return 'Critical Financial Alert';
      case 'warning':
        return 'Warning Alert';
      default:
        return 'Information Alert';
    }
  }
}