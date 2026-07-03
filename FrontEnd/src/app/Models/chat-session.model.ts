export type MessageSender = 'user' | 'ai';

export interface ChatMessage {
  id: string;
  sender: MessageSender;
  text: string;
  timestamp: Date;
  isError?: boolean;
}

export interface ChatSession {
  id: string;
  label: string;
  messages: ChatMessage[];
  createdAt: Date;
  lastActivityAt: Date;
}
