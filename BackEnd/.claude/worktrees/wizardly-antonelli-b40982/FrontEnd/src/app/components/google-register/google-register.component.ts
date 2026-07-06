import { Component, OnInit } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from "@angular/forms";
import { Router, RouterModule } from "@angular/router";
import { finalize } from "rxjs/operators";
import { AuthService } from "../../services/auth.service";
import { NotificationService } from "../../services/notification.service";

@Component({
  selector: "app-google-register",
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  templateUrl: "./google-register.component.html",
  styleUrls: ["./google-register.component.css"],
})
export class GoogleRegisterComponent implements OnInit {
  form!: FormGroup;
  isSubmitting = false;
  error = "";

  // Filled from router state passed by login component
  googleName   = "";
  googleEmail  = "";
  googleIdToken = "";

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    // Read Google profile data from router navigation state
    const state = history.state as { idToken?: string; email?: string; name?: string };

    if (!state?.idToken) {
      // If navigated here directly without state, redirect to login
      this.router.navigate(["/login"]);
      return;
    }

    this.googleIdToken = state.idToken;
    this.googleEmail   = state.email  ?? "";
    this.googleName    = state.name   ?? "";

    this.form = this.fb.group({
      role: ["Owner", [Validators.required]],
    });
  }

  submit(): void {
    if (this.form.invalid) return;

    const role = this.form.value.role;

    // Frontend guard: Admin cannot be selected
    if (role === "Admin") {
      this.error = "Admin role cannot be self-assigned.";
      return;
    }

    this.isSubmitting = true;
    this.error = "";

    this.auth.googleRegister(this.googleIdToken, role).pipe(
      finalize(() => (this.isSubmitting = false))
    ).subscribe({
      next: (res) => {
        this.notificationService.success(
          `Welcome to FinSight! Your account has been created.`,
          "Registration successful"
        );
        // Navigate based on role
        if (res.role === "Admin") {
          this.router.navigate(["/app/admin-dashboard"]);
        } else {
          this.router.navigate(["/app/dashboard"]);
        }
      },
      error: (err) => {
        console.error("Google register error:", err);
        this.error =
          err?.error?.message ||
          (Array.isArray(err?.error) ? err.error.join(", ") : null) ||
          "Registration failed. Please try again.";
        this.notificationService.danger(this.error, "Registration failed");
      },
    });
  }
}
