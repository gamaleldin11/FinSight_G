import {
  Component,
  OnInit,
  OnDestroy,
  ViewChild,
  ElementRef,
  AfterViewChecked
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, NavigationEnd } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { ChatService } from '../../services/chat.service';
import { AuthService } from '../../services/auth.service';

interface ChatMessage {
  sender: 'user' | 'ai';
  text: string;
  timestamp: Date;
}

@Component({
  selector: 'app-chat-widget',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chat-widget.component.html',
  styleUrls: ['./chat-widget.component.css'],
})
export class ChatWidgetComponent implements OnInit, OnDestroy, AfterViewChecked {
  @ViewChild('messagesContainer') private messagesContainer?: ElementRef<HTMLDivElement>;

  isLoggedIn = false;
  isOpen = false;
  isLoading = false;
  userInput = '';
  sessionId = '';
  messages: ChatMessage[] = [];

  private shouldScroll = false;
  private routerSub?: Subscription;

  constructor(
    private chatService: ChatService,
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.sessionId = this.generateSessionId();
    this.resetConversation();

    // Evaluate auth state now and re-evaluate after every navigation
    // (login redirects to the dashboard, logout redirects to /login).
    this.isLoggedIn = this.authService.isAuthenticated;
    this.routerSub = this.router.events
      .pipe(filter((e) => e instanceof NavigationEnd))
      .subscribe(() => {
        const loggedIn = this.authService.isAuthenticated;
        if (!loggedIn && this.isLoggedIn) {
          // User just signed out — close the panel and clear the thread.
          this.isOpen = false;
          this.resetConversation();
        }
        this.isLoggedIn = loggedIn;
      });
  }

  ngOnDestroy(): void {
    this.routerSub?.unsubscribe();
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  toggle(): void {
    this.isOpen = !this.isOpen;
    if (this.isOpen) {
      this.shouldScroll = true;
    }
  }

  sendMessage(): void {
    const text = this.userInput.trim();
    if (!text || this.isLoading) {
      return;
    }

    this.messages.push({ sender: 'user', text, timestamp: new Date() });
    this.userInput = '';
    this.isLoading = true;
    this.shouldScroll = true;

    this.chatService.ask(text, this.sessionId).subscribe({
      next: (res) => {
        // Keep reusing the session the backend confirms for this conversation.
        if (res.sessionId) {
          this.sessionId = res.sessionId;
        }
        this.messages.push({
          sender: 'ai',
          text: res.answer,
          timestamp: new Date(),
        });
        this.isLoading = false;
        this.shouldScroll = true;
      },
      error: () => {
        this.messages.push({
          sender: 'ai',
          text: 'Sorry, something went wrong while reaching the assistant. Please try again.',
          timestamp: new Date(),
        });
        this.isLoading = false;
        this.shouldScroll = true;
      },
    });
  }

  trackByIndex(index: number): number {
    return index;
  }

  private resetConversation(): void {
    this.sessionId = this.generateSessionId();
    this.messages = [
      {
        sender: 'ai',
        text: 'Hi! I’m your FinSight assistant. Ask me anything about your finances.',
        timestamp: new Date(),
      },
    ];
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
