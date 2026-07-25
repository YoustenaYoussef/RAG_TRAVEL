import { Component, signal, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface ChatMessage {
  role: string;
  content: string;
}

interface ConversationSummaryDto {
  id: string;
  title: string;
  createdAt: string;
}

interface ConversationDto {
  id: string;
  title: string;
  createdAt: string;
  messages: ChatMessage[];
}

@Component({
  selector: 'app-root',
  imports: [FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {
  conversations = signal<ConversationSummaryDto[]>([]);
  currentConversationId = signal<string | null>(null);
  currentConversationTitle = signal<string>('محادثة جديدة');
  messages = signal<ChatMessage[]>([]);
  
  userInput = signal<string>('');
  isLoading = signal<boolean>(false);
  isListLoading = signal<boolean>(false);
  
  private baseUrl = 'http://localhost:5298/api/chat';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    this.loadConversations(true);
  }

  loadConversations(selectFirst: boolean = false) {
    this.isListLoading.set(true);
    this.http.get<ConversationSummaryDto[]>(`${this.baseUrl}/conversations`).subscribe({
      next: (data) => {
        this.conversations.set(data);
        this.isListLoading.set(false);

        if (selectFirst && data.length > 0) {
          this.selectConversation(data[0].id);
        } else if (data.length === 0) {
          this.startNewConversation();
        }
      },
      error: (err) => {
        this.isListLoading.set(false);
        console.error('Failed to load conversations', err);
      }
    });
  }

  selectConversation(id: string) {
    this.currentConversationId.set(id);
    const summary = this.conversations().find(c => c.id === id);
    if (summary) {
      this.currentConversationTitle.set(summary.title);
    }
    this.isLoading.set(true);

    this.http.get<ConversationDto>(`${this.baseUrl}/conversations/${id}`).subscribe({
      next: (data) => {
        this.messages.set(data.messages);
        this.isLoading.set(false);
        this.scrollToBottom();
      },
      error: (err) => {
        this.isLoading.set(false);
        console.error('Failed to load conversation details', err);
      }
    });
  }

  startNewConversation() {
    this.isLoading.set(true);
    this.http.post<ConversationDto>(`${this.baseUrl}/conversations`, { title: 'محادثة جديدة' }).subscribe({
      next: (data) => {
        this.currentConversationId.set(data.id);
        this.currentConversationTitle.set(data.title);
        this.messages.set(data.messages);
        this.isLoading.set(false);
        this.scrollToBottom();
        // Refresh list
        this.loadConversations(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        console.error('Failed to start new conversation', err);
      }
    });
  }

  sendMessage() {
    const text = this.userInput().trim();
    const convoId = this.currentConversationId();
    if (!text || this.isLoading() || !convoId) return;

    // Append user message immediately
    this.messages.update(prev => [...prev, { role: 'user', content: text }]);
    this.userInput.set('');
    this.isLoading.set(true);
    this.scrollToBottom();

    this.http.post<ConversationDto>(`${this.baseUrl}/send`, {
      conversationId: convoId,
      message: text
    }).subscribe({
      next: (data) => {
        this.messages.set(data.messages);
        this.isLoading.set(false);
        this.scrollToBottom();
        // If the title changed, reload list
        if (data.title !== this.currentConversationTitle()) {
          this.currentConversationTitle.set(data.title);
          this.loadConversations(false);
        }
      },
      error: (err) => {
        this.isLoading.set(false);
        this.messages.update(prev => [
          ...prev,
          { role: 'assistant', content: 'عفواً، حدث خطأ في الاتصال بالخادم. يرجى المحاولة مرة أخرى بعد قليل.' }
        ]);
        this.scrollToBottom();
      }
    });
  }

  regenerateResponse() {
    const convoId = this.currentConversationId();
    if (!convoId || this.isLoading() || this.messages().length < 2) return;

    this.isLoading.set(true);
    this.scrollToBottom();

    this.http.post<ConversationDto>(`${this.baseUrl}/regenerate`, {
      conversationId: convoId
    }).subscribe({
      next: (data) => {
        this.messages.set(data.messages);
        this.isLoading.set(false);
        this.scrollToBottom();
      },
      error: (err) => {
        this.isLoading.set(false);
        this.messages.update(prev => [
          ...prev,
          { role: 'assistant', content: 'عفواً، فشلت محاولة إعادة توليد الرد. يرجى المحاولة لاحقاً.' }
        ]);
        this.scrollToBottom();
      }
    });
  }

  deleteConversation(id: string, event: Event) {
    event.stopPropagation();
    if (!confirm('هل أنت متأكد من رغبتك في حذف هذه المحادثة؟')) return;

    this.http.delete<{ success: boolean }>(`${this.baseUrl}/conversations/${id}`).subscribe({
      next: (res) => {
        if (this.currentConversationId() === id) {
          this.currentConversationId.set(null);
          this.messages.set([]);
          this.currentConversationTitle.set('محادثة جديدة');
        }
        this.loadConversations(true);
      },
      error: (err) => {
        console.error('Failed to delete conversation', err);
      }
    });
  }

  scrollToBottom() {
    setTimeout(() => {
      const chatBody = document.getElementById('chat-body');
      if (chatBody) {
        chatBody.scrollTop = chatBody.scrollHeight;
      }
    }, 50);
  }
}
