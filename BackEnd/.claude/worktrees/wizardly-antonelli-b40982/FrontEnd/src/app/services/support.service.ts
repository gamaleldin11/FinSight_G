import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface SupportTicketRequest {
  fullName: string;
  email: string;
  subject: string;
  message: string;
  requestAdminPrivileges: boolean;
}

export interface SupportTicketResponse {
  id: number;
  userId: string;
  fullName: string;
  email: string;
  subject: string;
  message: string;
  requestAdminPrivileges: boolean;
  status: string;
  adminResponse?: string;
  createdAt: string;
}

export interface AdminRespondRequest {
  response: string;
  status?: string;
}

@Injectable({
  providedIn: 'root'
})
export class SupportService {

  constructor(private http: HttpClient) {}

  /**
   * Submit a new support ticket (any authenticated user).
   */
  submitTicket(dto: SupportTicketRequest): Observable<{ message: string; ticketId: number }> {
    return this.http.post<{ message: string; ticketId: number }>(
      `${environment.apiUrl}/Support/tickets`,
      dto
    );
  }

  /**
   * Get the current user's own tickets.
   */
  getMyTickets(): Observable<SupportTicketResponse[]> {
    return this.http.get<SupportTicketResponse[]>(
      `${environment.apiUrl}/Support/tickets/my`
    );
  }

  /**
   * Get all tickets — Admin only.
   */
  getAllTickets(status?: string): Observable<SupportTicketResponse[]> {
    const params = status ? `?status=${status}` : '';
    return this.http.get<SupportTicketResponse[]>(
      `${environment.apiUrl}/Support/tickets${params}`
    );
  }

  /**
   * Respond to a ticket — Admin only.
   */
  respondToTicket(id: number, dto: AdminRespondRequest): Observable<any> {
    return this.http.put(
      `${environment.apiUrl}/Support/tickets/${id}/respond`,
      dto
    );
  }
}
