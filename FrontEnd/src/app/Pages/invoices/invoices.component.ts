import {
  Component,
  OnInit,
  ChangeDetectionStrategy,
  ChangeDetectorRef,
} from "@angular/core";
import { ForecastService, InvoiceBill } from "../../services/forecast.service";
import { NotificationService } from "../../services/notification.service";

@Component({
  selector: "app-invoices",
  templateUrl: "./invoices.component.html",
  styleUrls: ["./invoices.component.css"],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InvoicesComponent implements OnInit {
  invoices: InvoiceBill[] = [];
  activeFilter: "All" | "Settled" | "Overdue" | "Pending" = "All";
  loading = false;
  pageNumber = 1;
  pageSize = 20;
  totalRecords = 0;
  totalPages = 0;

  // Modal state
  showConfirmModal = false;
  selectedInvoice: InvoiceBill | null = null;
  processingPaid = false;

  constructor(
    private forecastService: ForecastService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef,
  ) {}

  ngOnInit(): void {
    this.loadInvoices();
  }

  loadInvoices(pageNumber: number = 1): void {
    this.loading = true;
    this.cdr.markForCheck();
    this.pageNumber = pageNumber;

    const status =
      this.activeFilter === "All"
        ? undefined
        : this.activeFilter === "Settled"
          ? "Paid"
          : this.activeFilter;

    this.forecastService
      .getInvoices(this.pageNumber, this.pageSize, status)
      .subscribe({
        next: (res) => {
          this.invoices = res.data || [];
          this.totalRecords = res.totalRecords;
          this.totalPages = res.totalPages;
          this.loading = false;
          this.cdr.markForCheck();
        },
        error: (err) => {
          console.error("Failed to load invoices", err);
          this.notificationService.danger(
            "Could not load invoices. Please try again.",
            "Error",
          );
          this.loading = false;
          this.cdr.markForCheck();
        },
      });
  }

  openConfirmModal(invoice: InvoiceBill): void {
    if (invoice.status === "Paid") return;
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
    const actionLabel =
      this.selectedInvoice.type === "Receivable" ? "Received" : "Paid";

    this.forecastService.markInvoiceAsPaid(invoiceId).subscribe({
      next: (updatedInvoice) => {
        this.notificationService.success(
          `Invoice ${invNumber} was marked as ${actionLabel}.`,
          "Payment Recorded",
        );
        this.processingPaid = false;
        this.closeConfirmModal();
        this.loadInvoices(this.pageNumber); // Refresh current page
      },
      error: (err) => {
        console.error("Failed to mark invoice as paid", err);
        const errMsg =
          err?.error?.Error ||
          "Unable to update payment status. Please try again.";
        this.notificationService.danger(errMsg, "Payment Failed");
        this.processingPaid = false;
        this.cdr.markForCheck();
      },
    });
  }

  nextPage(): void {
    if (this.pageNumber < this.totalPages) {
      this.loadInvoices(this.pageNumber + 1);
    }
  }

  prevPage(): void {
    if (this.pageNumber > 1) {
      this.loadInvoices(this.pageNumber - 1);
    }
  }

  setFilter(filter: "All" | "Settled" | "Overdue" | "Pending"): void {
    this.activeFilter = filter;
    this.loadInvoices(1);
  }

  getDaysLeftText(invoice: InvoiceBill): string {
    if (invoice.status === "Paid") {
      return "";
    }
    const days = invoice.daysLeft;
    if (days < 0) {
      const absDays = Math.abs(days);
      return `${absDays} day${absDays > 1 ? "s" : ""} overdue`;
    } else if (days === 0) {
      return "Due today";
    } else {
      return `${days} day${days > 1 ? "s" : ""} remaining`;
    }
  }
}
