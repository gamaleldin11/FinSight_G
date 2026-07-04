import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from "@angular/forms";
import { finalize } from "rxjs/operators";
import { SupportService } from "../../services/support.service";
import { NotificationService } from "../../services/notification.service";
import { AuthService } from "../../services/auth.service";

@Component({
  selector: "app-support",
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: "./support.component.html",
  styleUrls: ["./support.component.css"],
})
export class SupportComponent implements OnInit {
  form!: FormGroup;
  isSubmitting = false;
  isSubmitted  = false;
  error = "";

  constructor(
    private fb: FormBuilder,
    private supportService: SupportService,
    private notificationService: NotificationService,
    private authService: AuthService,
  ) {}

  ngOnInit(): void {
    // Pre-fill user info if available
    this.form = this.fb.group({
      fullName:              ["", [Validators.required, Validators.maxLength(255)]],
      email:                 ["", [Validators.required, Validators.email, Validators.maxLength(255)]],
      subject:               ["", [Validators.required, Validators.maxLength(500)]],
      message:               ["", [Validators.required, Validators.maxLength(4000)]],
      requestAdminPrivileges: [false],
    });

    // Auto-fill from profile if logged in
    this.authService.getProfile().subscribe({
      next: (profile) => {
        this.form.patchValue({
          fullName: profile.fullName,
          email:    profile.email,
        });
      },
      error: () => {
        // Silently ignore — form will be empty and user fills it manually
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.notificationService.warning(
        "Please complete all required fields.",
        "Incomplete form"
      );
      return;
    }

    this.isSubmitting = true;
    this.error = "";

    this.supportService.submitTicket(this.form.value).pipe(
      finalize(() => (this.isSubmitting = false))
    ).subscribe({
      next: () => {
        this.isSubmitted = true;
        this.notificationService.success(
          "Your message has been received. We'll get back to you shortly!",
          "Ticket submitted"
        );
      },
      error: (err) => {
        console.error("Support ticket error:", err);
        this.error =
          err?.error?.message ||
          "Failed to submit your ticket. Please try again.";
        this.notificationService.danger(this.error, "Submission failed");
      }
    });
  }

  resetForm(): void {
    this.isSubmitted = false;
    this.form.reset({ requestAdminPrivileges: false });
    // Re-fetch profile to re-fill name/email
    this.authService.getProfile().subscribe({
      next: (profile) => this.form.patchValue({ fullName: profile.fullName, email: profile.email }),
      error: () => {}
    });
  }

  isFieldInvalid(field: string): boolean {
    const ctrl = this.form.get(field);
    return !!ctrl && ctrl.invalid && (ctrl.dirty || ctrl.touched);
  }
}
