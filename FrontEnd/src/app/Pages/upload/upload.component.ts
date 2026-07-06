import { Component } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { NotificationService } from "../../services/notification.service";

@Component({
  selector: "app-upload",
  templateUrl: "./upload.component.html",
  styleUrls: ["./upload.component.css"],
})
export class UploadComponent {
  selectedFile: File | null = null;
  statusMessage = "";
  isUploading = false;
  uploadType: "invoices" | "transactions" = "transactions";

  constructor(
    private http: HttpClient,
    private notificationService: NotificationService,
  ) {}

  onFileSelected(event: any, type: "transactions" | "invoices"): void {
    if (event.target.files && event.target.files.length > 0) {
      this.selectedFile = event.target.files[0];
      this.uploadType = type;
      this.statusMessage = "";
    }
    // Clear the input's value so selecting the SAME file again still fires (change).
    // Browsers only raise (change) when the value differs; after a successful upload the
    // input still held the old file, so re-picking it did nothing until a page refresh.
    event.target.value = "";
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
  }

  onDrop(event: DragEvent, type: "transactions" | "invoices"): void {
    event.preventDefault();
    if (event.dataTransfer?.files && event.dataTransfer.files.length > 0) {
      this.selectedFile = event.dataTransfer.files[0];
      this.uploadType = type;
      this.statusMessage = "";
    }
  }

  clearSelection(): void {
    this.selectedFile = null;
    this.statusMessage = "";
  }

  uploadFile(): void {
    if (!this.selectedFile) {
      this.statusMessage = "Please select a CSV file to upload.";
      this.notificationService.warning(
        "Please select a CSV file to upload.",
        "No file selected",
      );
      return;
    }

    const formData = new FormData();
    const fileKey = this.uploadType === "invoices" ? "file" : "File";
    formData.append(fileKey, this.selectedFile);

    this.isUploading = true;
    this.statusMessage = "Processing CSV data...";
    this.notificationService.info(
      "Upload started. Please wait while your file is being processed.",
      "Uploading file",
    );

    const url =
      this.uploadType === "invoices"
        ? "/api/Invoice/upload"
        : "/api/Transactions/upload";

    this.http.post(url, formData).subscribe({
      next: (response: any) => {
        this.isUploading = false;
        this.statusMessage =
          response.Message || "File imported and parsed successfully!";
        this.selectedFile = null;
        this.notificationService.success(this.statusMessage, "Upload complete");
      },
      error: (err) => {
        this.isUploading = false;
        console.error(err);
        this.statusMessage =
          err.error?.Error ||
          err.error?.Message ||
          "Failed to upload file. Please verify CSV format and header mappings.";
        this.notificationService.danger(this.statusMessage, "Upload failed");
      },
    });
  }
}
