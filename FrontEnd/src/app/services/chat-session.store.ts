import { Injectable, signal, computed } from '@angular/core';
import { ChatSession, ChatMessage } from '../Models/chat-session.model';

@Injectable({ providedIn: 'root' })
export class ChatSessionStore {

  // ── Private writable signals (single source of truth) ─────────────────
  private readonly _sessions = signal<ChatSession[]>([]);
  private readonly _activeSessionId = signal<string | null>(null);

  // ── Public read-only views ─────────────────────────────────────────────
  readonly sessions = this._sessions.asReadonly();
  readonly activeSessionId = this._activeSessionId.asReadonly();

  /** The full ChatSession object for the currently active session. */
  readonly activeSession = computed<ChatSession | null>(() => {
    const id = this._activeSessionId();
    return this._sessions().find(s => s.id === id) ?? null;
  });

  /** Convenience: just the messages for the active session. */
  readonly activeMessages = computed<ChatMessage[]>(() =>
    this.activeSession()?.messages ?? []
  );

  // ── Mutations ──────────────────────────────────────────────────────────

  /**
   * Creates a brand-new session, sets it as active, and returns its id.
   * Call this when the user clicks "New Chat" on the Assistant page.
   */
  createSession(label = 'New Chat'): string {
    const id = crypto.randomUUID();
    const welcomeMsg: ChatMessage = {
      id: crypto.randomUUID(),
      sender: 'ai',
      text: 'Hello! I am your FinSight Virtual CFO. Ask me anything about your finances.',
      timestamp: new Date(),
    };
    const session: ChatSession = {
      id,
      label,
      messages: [welcomeMsg],
      createdAt: new Date(),
      lastActivityAt: new Date(),
    };
    this._sessions.update(sessions => [session, ...sessions]);
    this._activeSessionId.set(id);
    return id;
  }

  /**
   * Switches the active session. Both the page and widget react instantly
   * because they both read from the same activeSession computed signal.
   */
  setActiveSession(id: string): void {
    if (this._sessions().some(s => s.id === id)) {
      this._activeSessionId.set(id);
    }
  }

  /**
   * Appends a message to a specific session's history.
   * Uses an immutable update so Angular change detection fires correctly.
   */
  appendMessage(sessionId: string, message: Omit<ChatMessage, 'id'>): void {
    let sanitizedText = message.text;
    if (message.sender === 'ai') {
      sanitizedText = sanitizedText.replace(/\$/g, 'EGP ');
    }
    const newMsg: ChatMessage = { id: crypto.randomUUID(), ...message, text: sanitizedText };
    this._sessions.update(sessions =>
      sessions.map(s => {
        if (s.id !== sessionId) return s;
        // Auto-label the session from the first user message
        const label = s.messages.length === 1 && message.sender === 'user'
          ? message.text.slice(0, 40) + (message.text.length > 40 ? '…' : '')
          : s.label;
        return {
          ...s,
          label,
          messages: [...s.messages, newMsg],
          lastActivityAt: new Date(),
        };
      })
    );
  }

  /**
   * Guarantees at least one session exists.
   * Safe to call multiple times — no-ops if sessions already exist.
   */
  ensureDefaultSession(): void {
    if (this._sessions().length === 0) {
      this.createSession('Session 1');
    }
  }
}
