import {
  Component,
  OnInit,
  ViewChild,
  ElementRef,
  AfterViewChecked,
  inject,
  signal
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChatService } from '../../services/chat.service';
import { ChatSessionStore } from '../../services/chat-session.store';
import { ChatSession } from '../../Models/chat-session.model';

@Component({
  selector: 'app-assistant',
  templateUrl: './assistant.component.html',
  styleUrls: ['./assistant.component.css']
})
export class AssistantComponent implements OnInit, AfterViewChecked {
  @ViewChild('messagesContainer') private messagesContainer?: ElementRef<HTMLDivElement>;

  private chatService = inject(ChatService);
  readonly store = inject(ChatSessionStore);

  userInput = '';
  isTyping = signal(false);

  private shouldScroll = false;

  ngOnInit(): void {
    // Guarantee at least one session exists when the page loads
    this.store.ensureDefaultSession();
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  // ── Session management ───────────────────────────────────────────────

  newChat(): void {
    const label = `Session ${this.store.sessions().length + 1}`;
    this.store.createSession(label);
    this.shouldScroll = true;
  }

  selectSession(session: ChatSession): void {
    this.store.setActiveSession(session.id);
    this.shouldScroll = true;
  }

  // ── Messaging ────────────────────────────────────────────────────────

  sendMessage(): void {
    const text = this.userInput.trim();
    const sessionId = this.store.activeSessionId();
    if (!text || this.isTyping() || !sessionId) return;

    this.store.appendMessage(sessionId, { sender: 'user', text, timestamp: new Date() });
    this.userInput = '';
    this.isTyping.set(true);
    this.shouldScroll = true;

    this.chatService.ask(text, sessionId).subscribe({
      next: (res) => {
        this.store.appendMessage(sessionId, {
          sender: 'ai',
          text: res.answer,
          timestamp: new Date(),
        });
        this.isTyping.set(false);
        this.shouldScroll = true;
      },
      error: () => {
        this.store.appendMessage(sessionId, {
          sender: 'ai',
          text: 'Sorry, I am having trouble reaching my cognitive services. Please try again.',
          timestamp: new Date(),
          isError: true,
        });
        this.isTyping.set(false);
        this.shouldScroll = true;
      },
    });
  }

  selectPrompt(promptText: string): void {
    this.userInput = promptText;
    this.sendMessage();
  }

  trackById(_: number, item: { id: string }): string {
    return item.id;
  }

  private scrollToBottom(): void {
    const el = this.messagesContainer?.nativeElement;
    if (el) el.scrollTop = el.scrollHeight;
  }
}
