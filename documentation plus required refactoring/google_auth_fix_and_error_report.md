# FinSight — Google Auth Fix & Console-Error Report

**Date:** 2026-07-04
**Branch:** `semi-complete-app`
**Scope:** Why Google authentication was not working, how it was fixed on the backend, and a root-cause + remediation for every error currently showing in the browser console.

---

## 1. Executive summary

There are **two independent problems** stacked on top of each other. They look like one bug but are not:

| Layer | Symptom | Root cause | Where it's fixed |
|-------|---------|-----------|------------------|
| **Backend token validation** | Every Google token rejected with `400 Invalid or expired Google token` | `Google:ClientId` missing from `appsettings.json`; NuGet package not restored; DB tables not migrated | **Fixed in this session (code/config/DB)** |
| **Frontend ↔ Google handshake** | `accounts.google.com/gsi/status … 403` and no token ever issued | Origin `http://localhost:4200` is **not registered** as an *Authorized JavaScript origin* for the OAuth client in Google Cloud Console | **Google Cloud Console setting — outside the codebase** |
| **Downstream effect** | `401 Unauthorized` on `/api/invoices`, `/api/forecast/latest`, `/api/Account/profile` | Those endpoints are `[Authorize]`-protected and no valid session existed, because login never completed | Resolves automatically once login succeeds |

**Key insight:** The `401`s are not a separate bug — they are the *consequence* of the login never completing. Fix the login (backend fix ✅ + Google Console origin ⬜) and the `401`s disappear.

---

## 2. How Google Auth was made to work (backend)

### 2.1 What was broken before

The merged feature code (`feat/auth-support-updates`) was structurally complete but **non-functional at runtime** for three reasons:

1. **Missing config key.** `GoogleAuthService.ValidateGoogleTokenAsync` reads `Google:ClientId`:

   ```csharp
   // Services/GoogleAuthService.cs:25
   var clientId = _configuration["Google:ClientId"];
   if (string.IsNullOrEmpty(clientId))
   {
       _logger.LogError("Google ClientId is not configured in appsettings.json");
       return null;   // ← every token rejected here, before validation even runs
   }
   ```

   `appsettings.json` had **no `Google` section**, so this returned `null` for *every* request. The controller then always responded `400 Invalid or expired Google token` — even for a perfectly valid Google token.

2. **Package not restored.** `BackEnd.csproj` referenced `Google.Apis.Auth 1.75.0` (added by the merge) but it had never been restored locally, so the project would not build.

3. **Database not migrated.** Three pending EF migrations (`AddSupportTicketTable`, `AddSupportTickets`, `MakeUserIdNullableInSupportTicket`) had not been applied, so the app would fault as soon as the support subsystem touched the DB.

### 2.2 What was changed

| # | Change | File / action | Notes |
|---|--------|---------------|-------|
| 1 | Added the `Google` config section (**add-only**) | `BackEnd/BackEnd/appsettings.json` | ClientId matched to the frontend's value. SQL connection string, JWT, LangFlow, Nixtla, Email, LLM sections **left untouched**. |
| 2 | Restored `Google.Apis.Auth 1.75.0` | `dotnet restore` | |
| 3 | Applied 3 pending migrations | `dotnet ef database update` | Creates `SupportTickets` table etc. |
| 4 | Verified compile / boot / endpoint | `dotnet build`, `dotnet run`, live `curl` | 0 errors; endpoint validated a token through Google's library. |

The added section:

```jsonc
"Google": {
  // Must match the frontend GSI client ID in FrontEnd/src/index.html (meta name="google-client-id").
  // The backend validates the Google ID token's audience against this value.
  "ClientId": "900695095207-02c39g95cpcjvknje6u4fbe86h5ch5dv.apps.googleusercontent.com"
}
```

> **Why this exact value?** The frontend GSI library mints an ID token whose `aud` (audience) claim equals the client ID declared in `FrontEnd/src/index.html` (`<meta name="google-client-id" …>`). The backend's `GoogleJsonWebSignature.ValidationSettings.Audience` must contain that **same** client ID or validation fails. Frontend and backend must always share one client ID.

### 2.3 Proof it now works

- `dotnet build` → **0 errors** (47 pre-existing nullable warnings only).
- App boots: `Now listening on: https://localhost:7124` / `Application started`, no DI failure (so `GoogleAuthService`/`AccountController` resolve).
- `POST /api/Account/google-login` with a junk token → `400 Invalid or expired Google token`, and the server log shows **`GoogleAuthService` actually invoking Google's validator** (it got past the config check and failed only on decoding the junk token). A real token now flows through.

### 2.4 Bonus bug fixed by the same merge

`TokenService.cs` previously had an **inverted condition** that ignored the configured JWT expiry and would crash if the setting were missing:

```csharp
// BEFORE (bug): condition inverted — configured value never used
if (jwtSettings["ExpirationInMinutes"] == null) { timeinmin = jwtSettings["ExpirationInMinutes"]; }

// AFTER (fixed by the merge): reads the configured value correctly
if (jwtSettings["ExpirationInMinutes"] != null) { timeinmin = jwtSettings["ExpirationInMinutes"]!; }
```

Your configured `ExpirationInMinutes: 1440` (24 h) is now actually honored (was previously stuck at a hardcoded 60 min).

---

## 3. The console errors — root cause and fix for each

### 3.1 `401 Unauthorized` on `/api/invoices`, `/api/forecast/latest`, `/api/Account/profile`

```
:4200/api/invoices?pageNumber=1&pageSize=20   401 (Unauthorized)   → "Invoices error"
:4200/api/forecast/latest                     401 (Unauthorized)   → "Forecast error"
:4200/api/Account/profile                      401 (Unauthorized)   → "Failed to load profile"
```

**What it means.** All three targets are protected:

- `InvoiceController` → `[Authorize]` (`Controllers/InvoiceController.cs:16`)
- `ForecastController` → `[Authorize]` (`Controllers/ForecastController.cs:13`)
- `AccountController.GetProfile` → `[Authorize]` (`Controllers/AccountController.cs:357`)

ASP.NET Core returns `401` when a request to an `[Authorize]` endpoint carries **no valid JWT** — i.e. no `Authorization: Bearer …` header **and** no valid `jwt` HTTP-only cookie (or the token is expired/invalid).

**Why it's happening here.** The Angular dashboard/profile components fire these three calls automatically on load. Because Google Sign-In never completed (blocked by the `403` in §3.2), the frontend never stored a token and the backend never set a `jwt` cookie — so every protected call is unauthenticated → `401`. The interceptor then reacts:

```ts
// auth.interceptor.ts:30 — on 401, wipe token and bounce to /login
if (error.status === 401) { this.tokenService.removeToken(); this.router.navigate(['/login']); }
```

That is *correct, defensive behavior*, not a bug. The `401`s are a **symptom of "no session"**, not a flaw in the invoices/forecast/profile code.

**Reason (summary).** No authenticated session existed at the time of the request.

**Fix.** Establish a valid session, then the same calls return `200`:
- **Fastest path:** log in with a normal username/password (the traditional `POST /api/Account/Login` path is fully working and unaffected by Google). Once the token is stored, the interceptor attaches it and the `401`s stop.
- **Google path:** resolve the `403` in §3.2 so Google issues a token, `google-login` stores it, and the dashboard loads.
- **If it recurs after a working login:** the token expired (now 24 h thanks to the `TokenService` fix) — logging in again refreshes it.

There is **no code change required** for the `401`s themselves; they are the auth layer doing its job.

### 3.2 `403` on `accounts.google.com/gsi/status?client_id=900695095207-…`

```
accounts.google.com/gsi/status?client_id=900695095207-…   403 ()
```

**What it means.** `gsi/status` is Google Identity Services' FedCM / One-Tap **session-status probe**. Google returns `403` when the **calling origin is not authorized** for that OAuth 2.0 client, or when the browser's FedCM / third-party-cookie policy blocks the probe. In practice for a dev setup on `http://localhost:4200`, it is almost always the former: **`http://localhost:4200` is not listed as an *Authorized JavaScript origin*** on the OAuth client `900695095207-…` in Google Cloud Console. Google will not display the Sign-In / One-Tap prompt for an unregistered origin, so no ID token is ever produced.

**Reason (summary).** The dev origin is not whitelisted on the Google OAuth client (and/or FedCM/3rd-party cookies are blocked in the browser).

**Fix — Google Cloud Console (outside the repo; requires the account that owns the client ID):**

1. Go to **Google Cloud Console → APIs & Services → Credentials**.
2. Open the OAuth 2.0 Client ID ending `…-02c39g95cpcjvknje6u4fbe86h5ch5dv`.
3. Under **Authorized JavaScript origins**, add exactly:
   - `http://localhost:4200`
   - (add `http://localhost` too if One-Tap still complains; add your deployed origin later for prod)
4. Leave **Authorized redirect URIs** as-is — the ID-token / One-Tap flow used here does not need a redirect URI.
5. Save and wait a few minutes for Google to propagate; hard-refresh the app (the change can take up to ~5 min).

**Browser-side mitigations if the `403` persists after the origin is added:**
- Ensure **third-party cookies are allowed** for `accounts.google.com` (FedCM/One-Tap needs them). Incognito with "block third-party cookies" will 403.
- Try a Chromium-based browser with FedCM enabled, or use the popup **"Sign in with Google" button** flow (`google.accounts.id.renderButton`) instead of the silent One-Tap prompt — the popup flow is less sensitive to the status probe.

> **Note:** This `403` cannot be fixed from the codebase — the client ID, its authorized origins, and its consent screen live in Google Cloud Console. The application code is already correct (the same client ID is wired on both ends).

---

## 4. End-to-end flow once both fixes are in place

```
[Browser: localhost:4200]
   │  user clicks "Sign in with Google"
   ▼
Google GSI  ──(origin authorized ✅)──►  returns ID token (aud = 900695095207-…)
   │
   ▼
POST /api/Account/google-login { idToken }        (anonymous endpoint)
   │
   ▼
GoogleAuthService.ValidateGoogleTokenAsync
   │  validates signature + audience against Google:ClientId ✅
   ▼
 ┌─ existing user → issue JWT (HTTP-only cookie + JSON body) → role returned
 └─ new user      → { isNewUser:true } → frontend routes to /google-register
                                          → POST /api/Account/google-register { idToken, role }
                                          → account (and Company if Owner) created → JWT issued
   │
   ▼
Token stored (localStorage + cookie) → interceptor attaches it →
/api/invoices, /api/forecast/latest, /api/Account/profile now return 200 ✅
```

---

## 5. Action checklist

- [x] Add `Google:ClientId` to `appsettings.json` (backend) — **done**
- [x] Restore `Google.Apis.Auth` — **done**
- [x] Apply 3 EF migrations — **done**
- [x] Verify build + boot + endpoint — **done**
- [ ] **Add `http://localhost:4200` to Authorized JavaScript origins in Google Cloud Console** — *user action, fixes the 403 and therefore the 401s*
- [ ] Allow third-party cookies for `accounts.google.com` in the test browser (if 403 persists)
- [ ] (Optional, prod) add the production origin to the OAuth client and set the JWT cookie `Secure = true` over HTTPS

---

## 6. Related known issues (from prior reviews, not blocking Google auth)

- **CORS** is currently `SetIsOriginAllowed(origin => true)` + `AllowCredentials()` (`Program.cs:155`). This is what makes cookie auth work in dev, but it is permissive; tighten to an explicit origin list before production.
- Secrets (JWT key, DB password, API keys) remain committed in `appsettings.json`; rotate and move to user-secrets / environment variables before deploying. See `security_code_review_report.md`.
