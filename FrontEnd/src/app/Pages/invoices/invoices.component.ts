import { Component, OnInit, ChangeDetectionStrategy, ChangeDetectorRef } from '@angular/core';
import { ForecastService, InvoiceBill } from '../../services/forecast.service';
import { NotificationService } from '../../services/notification.service';

@Component({
  selector: 'app-invoices',
  templateUrl: './invoices.component.html',
  styleUrls: ['./invoices.component.css'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class InvoicesComponent implements OnInit {
  invoices: InvoiceBill[] = [];
  loading = false;
  
  // Modal state
  showConfirmModal = false;
  selectedInvoice: InvoiceBill | null = null;
  processingPaid = false;

  constructor(
    private forecastService: ForecastService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadInvoices();
  }

  loadInvoices(): void {
    this.loading = true;
    this.cdr.markForCheck();

    this.forecastService.getInvoices().subscribe({
      next: (data) => {
        this.invoices = data || [];
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: (err) => {
        console.error('Failed to load invoices', err);
        this.notificationService.danger('Could not load invoices. Please try again.', 'Error');
        this.loading = false;
        this.cdr.markForCheck();
      }
    });
  }

  openConfirmModal(invoice: InvoiceBill): void {
    if (invoice.status === 'Paid') return;
    this.selectedInvoice = invoice;
    this.showConfirmModal = true;
    this.cdr.markForCheck();
  }

  closeConfirmModal(): void {
    this.showConfirmModal = false;
    this.selectedInvoice = null;
    this.cdr.markForCheck();
  }

  confirmMarkAsPaid(): void {
    if (!this.selectedInvoice) return;

    this.processingPaid = true;
    this.cdr.markForCheck();

    const invoiceId = this.selectedInvoice.invoiceBillId;
    const invNumber = this.selectedInvoice.invoiceNumber;

    this.forecastService.markInvoiceAsPaid(invoiceId).subscribe({
      next: (updatedInvoice) => {
        this.notificationService.success(`Invoice ${invNumber} was marked as Paid.`, 'Payment Recorded');
        this.processingPaid = false;
        this.closeConfirmModal();
        this.loadInvoices(); // Refresh the list and forecast calculations
      },
      error: (err) => {
        console.error('Failed to mark invoice as paid', err);
        const errMsg = err?.error?.Error || 'Unable to update payment status. Please try again.';
        this.notificationService.danger(errMsg, 'Payment Failed');
        this.processingPaid = false;
        this.cdr.markForCheck();
      }
    });
  }

  getDaysLeftText(invoice: InvoiceBill): string {
    if (invoice.status === 'Paid') {
      return '';
    }
    const days = invoice.daysLeft;
    if (days < 0) {
      const absDays = Math.abs(days);
      return `${absDays} day${absDays > 1 ? 's' : ''} overdue`;
    } else if (days === 0) {
      return 'Due today';
    } else {
      return `${days} day${days > 1 ? 's' : ''} remaining`;
    }
  }
}
