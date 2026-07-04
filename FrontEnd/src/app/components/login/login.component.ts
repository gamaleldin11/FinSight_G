import { Component, OnInit } from "@angular/core";
import { Router } from "@angular/router";
import { FormBuilder, FormGroup, Validators } from "@angular/forms";
import { finalize } from "rxjs/operators";
import { AuthService } from "../../services/auth.service";
import { NotificationService } from "../../services/notification.service";

// Declare the global `google` object injected by the GSI script in index.html
declare const google: any;

@Component({
  selector: "app-login",
  templateUrl: "./login.component.html",
  styleUrls: [],
})
export class LoginComponent implements OnInit {
  loginForm!: FormGroup;
  error = "";
  isSubmitting = false;
  isGoogleLoading = false;

  constructor(
    private fb: FormBuilder,
    private auth: AuthService,
    private router: Router,
    private notificationService: NotificationService,
  ) {}

  ngOnInit(): void {
    this.loginForm = this.fb.group({
      userName: ["", [Validators.required]],
      password: ["", [Validators.required, Validators.minLength(6)]],
    });
  }

  // ─────────────────────────────────────────────
  // Traditional login
  // ─────────────────────────────────────────────

  submit(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      this.notificationService.warning(
        "Please enter your username and password.",
        "Login required",
      );
      return;
    }

    this.error = "";
    this.isSubmitting = true;
    this.notificationService.info("Signing you in...", "Login");

    this.auth
      .login(this.loginForm.value)
      .pipe(
        finalize(() => {
          this.isSubmitting = false;
        }),
      )
      .subscribe({
        next: () => {
          this.notificationService.success(
            "Signed in successfully.",
            "Login successful",
          );
          this.navigateByRole();
        },
        error: (err) => {
          console.error("Login error:", err);
          this.error = "User name or password is invalid.";
          this.notificationService.danger(this.error, "Login failed");
        },
      });
  }

  // ─────────────────────────────────────────────
  // Google Sign-In
  // ─────────────────────────────────────────────

  signInWithGoogle(): void {
    if (typeof google === "undefined") {
      this.notificationService.danger(
        "Google Sign-In is not available. Please check your internet connection.",
        "Google Sign-In unavailable",
      );
      return;
    }

    this.isGoogleLoading = true;

    // Initialize Google One Tap / Authorization Code flow
    const clientId = this.getGoogleClientId();

    google.accounts.oauth2.initTokenClient({
      client_id: clientId,
      scope: "openid email profile",
      callback: () => {}, // not used for ID token flow
    });

    // Use ID-token flow (Sign In With Google)
    google.accounts.id.initialize({
      client_id: clientId,
      callback: (response: any) => this.handleGoogleCallback(response),
      auto_select: false,
      cancel_on_tap_outside: true,
    });

    google.accounts.id.prompt((notification: any) => {
      if (
        notification.isNotDisplayed() ||
        notification.isSkippedMoment()
      ) {
        // Fallback: render button and trigger programmatically
        this.isGoogleLoading = false;
      }
    });
  }

  private handleGoogleCallback(response: { credential: string }): void {
    const idToken = response.credential;
    this.isGoogleLoading = true;

    this.auth.googleLogin(idToken).pipe(
      finalize(() => (this.isGoogleLoading = false))
    ).subscribe({
      next: (res) => {
        if (res.isNewUser) {
          // New user — redirect to role-selection page, carry data in router state
          this.router.navigate(["/google-register"], {
            state: {
              idToken: res.idToken,
              email: res.email,
              name: res.name,
            },
          });
        } else {
          this.notificationService.success("Signed in with Google!", "Welcome back");
          this.navigateByRole();
        }
      },
      error: (err) => {
        console.error("Google login error:", err);
        this.notificationService.danger(
          "Google sign-in failed. Please try again.",
          "Authentication error",
        );
      },
    });
  }

  // ─────────────────────────────────────────────
  // Helpers
  // ─────────────────────────────────────────────

  private navigateByRole(): void {
    const role = this.auth.getRole();
    console.log("Logged in role:", role);
    if (role === "Admin") {
      this.router.navigate(["/app/admin-dashboard"]);
    } else {
      this.router.navigate(["/app/dashboard"]);
    }
  }

  /**
   * Reads the Google Client ID from the meta tag if available,
   * falling back to a hardcoded placeholder (replace in production).
   */
  private getGoogleClientId(): string {
    const meta = document.querySelector('meta[name="google-client-id"]');
    return meta?.getAttribute("content") || "YOUR_GOOGLE_CLIENT_ID_HERE.apps.googleusercontent.com";
  }

  isFieldInvalid(fieldName: string): boolean {
    const field = this.loginForm.get(fieldName);
    return !!field && field.invalid && (field.dirty || field.touched);
  }
}
