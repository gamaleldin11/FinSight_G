import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SupportService, SupportTicketResponse } from '../../services/support.service';
import { NotificationService } from '../../services/notification.service';
import { ThemeService, AppTheme } from '../../services/theme.service';
import { SignalrService } from '../../services/signalr.service';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-admin-support',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin-support.component.html',
  styleUrls: ['./admin-support.component.css']
})
export class AdminSupportComponent implements OnInit, OnDestroy {
  private ticketUpdateSub?: Subscription;
  tickets: SupportTicketResponse[] = [];
  filteredTickets: SupportTicketResponse[] = [];
  
  loading = true;
  
  // Pagination
  currentPage = 1;
  pageSize = 10;
  
  // Filtering
  currentFilter: 'All' | 'Open' | 'In Progress' | 'Resolved' = 'All';
  
  constructor(
    private supportService: SupportService,
    private notificationService: NotificationService,
    private themeService: ThemeService,
    private signalrService: SignalrService
  ) {}

  ngOnInit(): void {
    this.loadTickets();
    this.ticketUpdateSub = this.signalrService.ticketUpdate$.subscribe(() => {
        this.loadTickets();
    });
  }

  ngOnDestroy(): void {
    if (this.ticketUpdateSub) {
      this.ticketUpdateSub.unsubscribe();
    }
  }

  loadTickets(): void {
    this.loading = true;
    this.supportService.getAllTickets().subscribe({
      next: (data) => {
        this.tickets = data;
        this.applyFilter(this.currentFilter);
        this.loading = false;
      },
      error: (err) => {
        console.error('Failed to load tickets', err);
        this.notificationService.danger('Failed to load tickets.');
        this.loading = false;
      }
    });
  }

  // --- Filtering ---
  
  setFilter(filter: 'All' | 'Open' | 'In Progress' | 'Resolved'): void {
    this.currentFilter = filter;
    this.applyFilter(filter);
  }

  applyFilter(filter: string): void {
    if (filter === 'All') {
      this.filteredTickets = [...this.tickets];
    } else {
      this.filteredTickets = this.tickets.filter(t => t.status === filter);
    }
    // Reset to first page whenever filter changes
    this.currentPage = 1;
  }

  // --- Pagination ---

  get totalPages(): number {
    return Math.ceil(this.filteredTickets.length / this.pageSize) || 1;
  }

  get endCount(): number {
    return Math.min(this.currentPage * this.pageSize, this.filteredTickets.length);
  }

  get paginatedTickets(): SupportTicketResponse[] {
    const start = (this.currentPage - 1) * this.pageSize;
    return this.filteredTickets.slice(start, start + this.pageSize);
  }

  nextPage(): void {
    if (this.currentPage < this.totalPages) {
      this.currentPage++;
    }
  }

  previousPage(): void {
    if (this.currentPage > 1) {
      this.currentPage--;
    }
  }
  
  // --- Actions ---

  markAsResolved(ticketId: number): void {
    this.supportService.respondToTicket(ticketId, { response: 'Marked as resolved by admin', status: 'Resolved' }).subscribe({
      next: () => {
        this.notificationService.success('Ticket marked as resolved');
        // Update local state without full reload
        const t = this.tickets.find(x => x.id === ticketId);
        if (t) t.status = 'Resolved';
        this.applyFilter(this.currentFilter);
      },
      error: (err) => {
        console.error(err);
        this.notificationService.danger('Failed to update ticket');
      }
    });
  }

  get currentTheme(): AppTheme {
    return this.themeService.currentTheme;
  }
}
