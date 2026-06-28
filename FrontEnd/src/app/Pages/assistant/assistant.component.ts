import { Component } from '@angular/core';
import { HttpClient } from '@angular/common/http';

interface ChatMessage {
  sender: 'user' | 'cfo';
  text: string;
  timestamp: Date;
}

@Component({
  selector: 'app-assistant',
  templateUrl: './assistant.component.html',
  styleUrls: ['./assistant.component.css']
})
export class AssistantComponent {
  userInput = '';
  isTyping = false;
  messages: ChatMessage[] = [
    {
      sender: 'cfo',
      text: 'Hello! I am your virtual CFO. Ask me anything about your current cash position, safety thresholds, or expense optimization strategy.',
      timestamp: new Date()
    }
  ];

  constructor(private http: HttpClient) {}

  sendMessage(): void {
    const text = this.userInput.trim();
    if (!text) {
      return;
    }

    this.messages.push({
      sender: 'user',
      text,
      timestamp: new Date()
    });

    this.userInput = '';
    this.isTyping = true;

    this.http.post<any>('/api/Forecast/chat', { Message: text }).subscribe({
      next: (res) => {
        this.isTyping = false;
        this.messages.push({
          sender: 'cfo',
          text: res.Response,
          timestamp: new Date()
        });
      },
      error: (err) => {
        this.isTyping = false;
        console.error(err);
        this.messages.push({
          sender: 'cfo',
          text: 'Sorry, I am having trouble connecting to my cognitive services. Please verify that your LLM credentials are set up or try again.',
          timestamp: new Date()
        });
      }
    });
  }

  selectPrompt(promptText: string): void {
    this.userInput = promptText;
    this.sendMessage();
  }
}
