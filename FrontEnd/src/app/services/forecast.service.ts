import { Injectable } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { Observable } from "rxjs";
import { environment } from "../../environments/environment";

export interface ForecastDataPoint {
  date: string;
  value: number;
}

export interface ForecastSummary {
  forecastDate: string;
  cash30Days: number;
  cash60Days: number;
  cash90Days: number;
  revenue30Days: number;
  expense30Days: number;
  riskLevel: string;
  aiExplanation: string;
  historicalPoints: ForecastDataPoint[];
  predictedPoints: ForecastDataPoint[];
}

export interface InvoiceBill {
  invoiceBillId: number;
  invoiceNumber: string;
  vendorCustomer: string;
  issueDate: string;
  dueDate: string;
  amount: number;
  type: string; // "Receivable" (AR) or "Payable" (AP)
  status: string; // "Pending", "Paid", "Overdue"
  paymentDate?: string;
  daysLeft: number;
}

export interface PaginatedResponse<T> {
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  data: T[];
}

@Injectable({
  providedIn: "root",
})
export class ForecastService {
  constructor(private http: HttpClient) {}

  /**
   * Fetches the latest forecast record for the authenticated user's company.
   * @returns Observable of ForecastSummary
   */
  getLatestForecast(): Observable<ForecastSummary> {
    return this.http.get<ForecastSummary>(
      `${environment.apiUrl}/Forecast/latest`,
    );
  }

  /**
   * Triggers a recalculation/regeneration of the forecast.
   * @returns Observable of the newly generated ForecastSummary
   */
  generateForecast(): Observable<ForecastSummary> {
    return this.http.post<ForecastSummary>(
      `${environment.apiUrl}/Forecast/generate`,
      null,
    );
  }

  /**
   * Fetches upcoming receivables and payables (invoices/bills) for the company.
   * Supports server-side paging with a max page size of 100.
   */
  getInvoices(
    pageNumber: number = 1,
    pageSize: number = 100,
    status?: string,
  ): Observable<PaginatedResponse<InvoiceBill>> {
    let params: any = {
      pageNumber: pageNumber.toString(),
      pageSize: pageSize.toString(),
    };

    if (status && status !== "All") {
      params.status = status;
    }

    return this.http.get<PaginatedResponse<InvoiceBill>>(
      `${environment.apiUrl}/invoices`,
      { params },
    );
  }

  /**
   * Marks a pending or overdue invoice/bill as paid.
   */
  markInvoiceAsPaid(id: number): Observable<InvoiceBill> {
    return this.http.post<InvoiceBill>(
      `${environment.apiUrl}/invoices/${id}/mark-paid`,
      null,
    );
  }

  /**
   * Advances the simulated day by a specific amount.
   */
  advanceTime(days: number = 1): Observable<any> {
    return this.http.post<any>(
      `${environment.apiUrl}/Dataset/advance-time?days=${days}`,
      null,
    );
  }
}
