import {
  Component,
  OnInit,
  ViewChild,
  ElementRef,
  AfterViewChecked
} from '@angular/core';
import { ChatService } from '../../services/chat.service';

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
export class AssistantComponent implements OnInit, AfterViewChecked {
  @ViewChild('messagesContainer') private messagesContainer?: ElementRef<HTMLDivElement>;

  userInput = '';
  isTyping = false;
  sessionId = '';
  messages: ChatMessage[] = [
    {
      sender: 'cfo',
      text: 'Hello! I am your virtual CFO. Ask me anything about your current cash position, safety thresholds, or expense optimization strategy.',
      timestamp: new Date()
    }
  ];

  private shouldScroll = false;

  constructor(private chatService: ChatService) {}

  ngOnInit(): void {
    this.sessionId = this.generateSessionId();
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  sendMessage(): void {
    const text = this.userInput.trim();
    if (!text || this.isTyping) {
      return;
    }

    this.messages.push({
      sender: 'user',
      text,
      timestamp: new Date()
    });

    this.userInput = '';
    this.isTyping = true;
    this.shouldScroll = true;

    this.chatService.ask(text, this.sessionId).subscribe({
      next: (res) => {
        if (res.sessionId) {
          this.sessionId = res.sessionId;
        }
        this.isTyping = false;
        this.messages.push({
          sender: 'cfo',
          text: res.answer,
          timestamp: new Date()
        });
        this.shouldScroll = true;
      },
      error: () => {
        this.isTyping = false;
        this.messages.push({
          sender: 'cfo',
          text: 'Sorry, I am having trouble connecting to my cognitive services. Please try again.',
          timestamp: new Date()
        });
        this.shouldScroll = true;
      }
    });
  }

  selectPrompt(promptText: string): void {
    this.userInput = promptText;
    this.sendMessage();
  }

  private generateSessionId(): string {
    const cryptoObj = window.crypto as Crypto | undefined;
    if (cryptoObj?.randomUUID) {
      return cryptoObj.randomUUID();
    }
    return 'sess-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 10);
  }

  private scrollToBottom(): void {
    const el = this.messagesContainer?.nativeElement;
    if (el) {
      el.scrollTop = el.scrollHeight;
    }
  }
}

