import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ChatAskRequest {
  question: string;
  sessionId: string;
}

export interface ChatAskResponse {
  answer: string;
  sessionId: string;
  timestamp: string;
}

@Injectable({
  providedIn: 'root'
})
export class ChatService {
  private readonly apiUrl = `${environment.apiUrl}/chat`;

  constructor(private http: HttpClient) { }

  // POST /api/chat/ask - the auth interceptor attaches the Bearer token automatically.
  ask(question: string, sessionId: string): Observable<ChatAskResponse> {
    const body: ChatAskRequest = { question, sessionId };
    return this.http.post<ChatAskResponse>(`${this.apiUrl}/ask`, body);
  }
}
