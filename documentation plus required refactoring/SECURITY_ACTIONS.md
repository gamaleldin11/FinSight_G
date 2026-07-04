# FinSight — Manual Security Actions (owner-only steps)

These steps require account/console access that cannot be automated from the codebase.
The production-readiness refactor **removed the secrets from the config files and untracked
them**, but the old values still exist in earlier Git commits on GitHub — so they must be
**rotated** to be truly safe. Rotating means: create a new secret, put it in your local
environment variables / user-secrets, then invalidate the old one.

> In .NET, nested config keys use a **double underscore** as the section separator in
> environment variables. Example: `JwtSettings:SecretKey` → `JwtSettings__SecretKey`.
> In Development you can instead use `dotnet user-secrets set "Section:Key" "value"`
> (run from `BackEnd/BackEnd`; the project already has a `UserSecretsId`).

---

## 1. GitHub Personal Access Token in the remote URL (highest urgency — grants push access)

Check:
```bash
git remote -v          # shows https://<token>@github.com/FatmaHaggag/FinSight.git
```
- **Revoke** the token: GitHub → *Settings → Developer settings → Personal access tokens* → find it → **Revoke**.
- **Remove it from the remote.** Either switch to SSH (recommended):
  ```bash
  git remote set-url origin git@github.com:FatmaHaggag/FinSight.git   # requires an SSH key on your GitHub account
  ```
  or use HTTPS with the Git Credential Manager (no token in the URL):
  ```bash
  git remote set-url origin https://github.com/FatmaHaggag/FinSight.git
  ```

## 2. JWT signing key — `JwtSettings:SecretKey`

Generate a new key (≥ 256-bit):
```bash
openssl rand -base64 48
```
PowerShell alternative:
```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
```
Set it: `JwtSettings__SecretKey` (env) or `dotnet user-secrets set "JwtSettings:SecretKey" "<value>"`.
Rotating invalidates existing tokens — everyone re-logs in once (expected).

## 3. SQL Server password — `ConnectionStrings:default`

Change the DB login's password (SSMS: *Security → Logins → password*, or your hosting panel),
then set the full connection string in `ConnectionStrings__default`.

## 4. Nixtla TimeGPT API key — `ForecastingSettings:ApiKey`

dashboard.nixtla.io → *API Keys* → revoke the `nixak-…` key, create a new one → set `ForecastingSettings__ApiKey`.

## 5. Groq / LLM API key — `LLMSettings:ApiKey`

console.groq.com → *API Keys* → delete the `gsk_…` key, create a new one → set `LLMSettings__ApiKey`.

## 6. LangFlow API key + Webhook secret — `LangFlow:ApiKey`, `LangFlow:WebhookSecret`

- Rotate the `sk-…` key in the LangFlow / ITI Gateway console → set `LangFlow__ApiKey`.
- Pick a new random `LangFlow:WebhookSecret` and set it in **two** places so they match:
  1. Backend: `LangFlow__WebhookSecret`.
  2. The LangFlow flow that calls our webhooks — set its `X-Webhook-Secret` request header to the same value.
  (The backend now **rejects** webhook calls whose header doesn't match — see `AgentWebhookController` / `ScenarioAgentToolsController`.)

## 7. Gmail app password — `EmailSettings:Password`

Google Account → *Security → 2-Step Verification → App passwords* → delete the leaked one,
generate a new 16-character app password → set `EmailSettings__Password`.

---

## 8. (Optional) Scrub Git history

History was **not** rewritten (per project decision). The old secrets remain in past commits,
but once you complete steps 1–7 those values are useless, which is the real fix.
If you later want them physically removed from history, use
[`git filter-repo`](https://github.com/newren/git-filter-repo) — this is **destructive** and
forces every collaborator to re-clone.

---

## Also outside the codebase (from `google_auth_fix_and_error_report.md`)

- Add `http://localhost:4200` (and your production origin) to **Authorized JavaScript origins**
  on the Google OAuth client in Google Cloud Console, or Google Sign-In returns `403`.
