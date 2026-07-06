import {
  Component,
  OnInit,
  OnDestroy,
  ViewChild,
  ElementRef,
  AfterViewChecked,
  inject,
  signal
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, NavigationEnd, RouterModule } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { ChatService } from '../../services/chat.service';
import { AuthService } from '../../services/auth.service';
import { ChatSessionStore } from '../../services/chat-session.store';

@Component({
  selector: 'app-chat-widget',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './chat-widget.component.html',
  styleUrls: ['./chat-widget.component.css'],
})
export class ChatWidgetComponent implements OnInit, OnDestroy, AfterViewChecked {
  @ViewChild('messagesContainer') private messagesContainer?: ElementRef<HTMLDivElement>;

  // ── Dependencies ─────────────────────────────────────────────────────
  private chatService = inject(ChatService);
  private authService = inject(AuthService);
  private router      = inject(Router);
  readonly store      = inject(ChatSessionStore);

  // ── Local UI state ───────────────────────────────────────────────────
  isLoggedIn  = false;
  isOpen      = signal(false);
  /** True when on /app/assistant — hides the bubble entirely */
  isHidden    = signal(false);
  isLoading   = signal(false);
  userInput   = '';

  private shouldScroll = false;
  private routerSub?: Subscription;

  ngOnInit(): void {
    this.store.ensureDefaultSession();
    this.isLoggedIn = this.authService.isAuthenticated;

    // Set initial hidden state (handles deep-links to /assistant on load)
    this.isHidden.set(this.router.url.includes('/app/assistant'));

    this.routerSub = this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((e: NavigationEnd) => {
        // Auth state tracking
        const loggedIn = this.authService.isAuthenticated;
        if (!loggedIn && this.isLoggedIn) {
          this.isOpen.set(false);
        }
        this.isLoggedIn = loggedIn;

        // Hide bubble on the dedicated assistant page (hash routing)
        this.isHidden.set(e.urlAfterRedirects.includes('/app/assistant'));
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
    this.isOpen.update(v => !v);
    if (this.isOpen()) this.shouldScroll = true;
  }

  sendMessage(): void {
    const text      = this.userInput.trim();
    const sessionId = this.store.activeSessionId();
    if (!text || this.isLoading() || !sessionId) return;

    this.store.appendMessage(sessionId, { sender: 'user', text, timestamp: new Date() });
    this.userInput = '';
    this.isLoading.set(true);
    this.shouldScroll = true;

    this.chatService.ask(text, sessionId).subscribe({
      next: (res) => {
        this.store.appendMessage(sessionId, {
          sender: 'ai',
          text: res.answer,
          timestamp: new Date(),
        });
        this.isLoading.set(false);
        this.shouldScroll = true;
      },
      error: () => {
        this.store.appendMessage(sessionId, {
          sender: 'ai',
          text: 'Sorry, something went wrong while reaching the assistant. Please try again.',
          timestamp: new Date(),
          isError: true,
        });
        this.isLoading.set(false);
        this.shouldScroll = true;
      },
    });
  }

  trackById(_: number, item: { id: string }): string {
    return item.id;
  }

  private scrollToBottom(): void {
    const el = this.messagesContainer?.nativeElement;
    if (el) el.scrollTop = el.scrollHeight;
  }
}
