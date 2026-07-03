# FinSight — Security & Code Review Report

**Branch reviewed:** `semi-complete-app`
**Baseline:** `main` (merge-base `6bfdf7a`) — 285 files changed, ~59k insertions
**Date:** 2026-07-03
**Method:** 8-angle high-effort review (correctness, removed-behavior, data-access/security, reuse, simplification, efficiency, altitude, conventions), each finding verified directly against source.

> Severity legend: 🔴 Critical · 🟠 High · 🟡 Medium · ⚪ Cleanup

---

## Executive summary

| # | Severity | Finding | Primary location |
|---|----------|---------|------------------|
| 1 | 🔴 | Unauthenticated LangFlow webhooks accept arbitrary cross-tenant IDs | `AgentWebhookController.cs`, `ScenarioAgentToolsController.cs` |
| 2 | 🔴 | `ScenariosController` has no `[Authorize]` | `Controllers/ScenariosController.cs` |
| 3 | 🔴 | IDOR — `UpdateTransactionAsync` ignores tenant ownership | `Services/TransactionService.cs:101` |
| 4 | 🔴 | Live secrets committed to source control (+ PAT in git remote) | `appsettings.json`, `appsettings.Production.json` |
| 5 | 🟠 | CORS reflects any origin **with credentials** | `Program.cs:141` |
| 6 | 🟠 | No global exception handling; controllers leak `ex.Message`, don't log | `InvoiceController.cs`, `Program.cs` |
| 7 | 🟠 | Background bulk-ingestion errors swallowed to `Console.WriteLine` | `DatasetController.cs:194` |
| 8 | 🟡 | `ForecastController` runs job with no error handling; Nixtla fallback removed | `ForecastController.cs:87`, `NixtlaTimeGptClient.cs` |
| 9 | 🟡 | Multi-tenancy enforced ad-hoc, not at the data layer | `Repositories/GenericRepository.cs:27` |
| 10 | 🟡 | Full-set materialization before paging/filtering; blocking startup & per-call clients | `DatasetController.cs`, `ForecastController.cs`, `Program.cs`, `EmailService.cs`, `HealthCheckExtensions.cs` |
| 11 | 🟡 | Silent data loss — CSV `VendorCustomer`/`Balance` dropped on import | `TransactionService.cs`, `BankStatementRecord.cs` |
| 12 | ⚪ | Redundancy & dead code (see §Cleanup) | multiple |

---

## 🔴 1. Unauthenticated LangFlow webhooks accept arbitrary cross-tenant IDs

**Files / lines**
- `BackEnd/BackEnd/Controllers/AgentWebhookController.cs:19` (class — no `[Authorize]`)
- `BackEnd/BackEnd/Controllers/AgentWebhookController.cs:40-46` (webhook-secret check **commented out**)
- `BackEnd/BackEnd/Controllers/ScenarioAgentToolsController.cs:15` (class — no `[Authorize]`)
- `BackEnd/BackEnd/Controllers/ScenarioAgentToolsController.cs:111` (`scenario-results` webhook, arbitrary `ScenarioForecastId` from body)

**Evidence**
```csharp
// AgentWebhookController.cs
// Note: In production, secure this via a shared secret or API key header
// var webhookSecret = _configuration["LangFlow:WebhookSecret"];
// if (!string.IsNullOrEmpty(webhookSecret))
//     if (!Request.Headers.TryGetValue("X-Webhook-Secret", out var headerSecret) || headerSecret != webhookSecret)
```
The secret `LangFlow:WebhookSecret = "FinSightSecureWebhookSecret2026"` **exists in config but is never enforced** — the validating code is commented out.

**Impact**
Any caller who can reach the API can POST to `/api/webhooks/langflow/cfo-alerts` and `/api/webhooks/langflow/scenario-results` with a `ForecastId` / `ScenarioForecastId` belonging to any company, injecting alerts and scenario results into other tenants' data.

**Remediation**
- Uncomment and enforce the `X-Webhook-Secret` header check (or move to authenticated service-to-service auth).
- Validate that the supplied `ForecastId`/`ScenarioForecastId` belongs to the resolved company before writing.

---

## 🔴 2. `ScenariosController` has no authorization

**Files / lines**
- `BackEnd/BackEnd/Controllers/ScenariosController.cs:11` (class — no `[Authorize]`)
- `BackEnd/BackEnd/Controllers/ScenariosController.cs:32` `CreateScenario([FromBody] CreateScenarioDto dto)`
- `BackEnd/BackEnd/Controllers/ScenariosController.cs:77` `AddEvent(int id, [FromBody] CreateScenarioEventDto dto)`

**Impact**
Unauthenticated callers can create, read, and mutate scenarios and events for any company. Combined with #1, the whole scenario-simulation surface is open.

**Remediation**
- Add `[Authorize]` to the controller.
- Derive `CompanyId` from the authenticated user's claims and scope every read/write; never trust a client-supplied company id.

---

## 🔴 3. IDOR — `UpdateTransactionAsync` ignores tenant ownership

**File / line:** `BackEnd/BackEnd/Services/TransactionService.cs:99-117`

**Evidence**
```csharp
public async Task<bool> UpdateTransactionAsync(int id, UpdateTransactionDto dto, string userName)
{
    var transaction = await _context.Transactions
        .FirstOrDefaultAsync(t => t.TransactionId == id && !t.IsDeleted);   // <-- no CompanyId filter
    if (transaction == null) return false;
    transaction.Amount = dto.Amount;
    // ...updates and saves...
}
```

**Impact**
A user in Company A can `PUT /api/transactions/{id}` for a transaction owned by Company B and silently overwrite its amount, date, balance, etc. Financial-record corruption across tenants.

**Remediation**
- Load with a `CompanyId` predicate derived from claims: `... && t.CompanyId == callerCompanyId`.
- Audit every other `FirstOrDefault(x => x.Id == id)` load in the services/repositories for the same pattern (Alerts, Invoices, Forecasts, Datasets, Scenarios).

---

## 🔴 4. Live secrets committed to source control

**Files / lines**
- `BackEnd/BackEnd/appsettings.json:3` (LangFlow API key — `sk-…` **[REDACTED — rotate]**)
- `BackEnd/BackEnd/appsettings.json:17` (Nixtla API key — `nixak-…` **[REDACTED — rotate]**)
- `BackEnd/BackEnd/appsettings.json:31` (JWT signing key **[REDACTED — rotate]**)
- `BackEnd/BackEnd/appsettings.json:42` (Gmail app password **[REDACTED — rotate]**)
- `BackEnd/BackEnd/appsettings.json:46` (Groq API key — `gsk_…` **[REDACTED — rotate]**)
- `BackEnd/BackEnd/appsettings.Production.json` (same classes of secrets)
- `BackEnd/BackEnd/publish-test/appsettings.Production.json` (secrets duplicated in build output — see §12)
- Git remote URL embeds a **GitHub Personal Access Token** in plaintext.

**Impact**
All keys are now in Git history on GitHub. Exposure enables forged alerts (LangFlow), quota-drain/DoS (Groq/Nixtla), and email impersonation (Gmail). The PAT allows push access to the repo.

**Remediation (do first — deletion alone is insufficient because they're in history)**
1. **Rotate every key/password and the PAT immediately.**
2. Move secrets to user-secrets / environment variables / a secret manager; keep only placeholders in `appsettings.json`.
3. Remove `appsettings.Production.json` and `publish-test/` from tracking; add to `.gitignore`.
4. Scrub history (e.g. `git filter-repo`) and switch the remote to SSH or a credential helper.

---

## 🟠 5. CORS reflects any origin with credentials

**File / line:** `BackEnd/BackEnd/Program.cs:141-144`

**Evidence**
```csharp
policy.SetIsOriginAllowed(origin => true)   // allow any origin
      .AllowAnyMethod()
      .AllowAnyHeader()
      .AllowCredentials();
```
Also note `RequireHttpsMetadata = false` at `Program.cs:121`, and a second permissive CORS policy `AllUsers` (`AllowAnyOrigin`) at `Program.cs:410` (inside the commented/legacy block — see §12).

**Impact**
Reflect-any-origin + `AllowCredentials()` lets a malicious site issue authenticated cross-origin requests with the victim's token (CSRF-style).

**Remediation**
- Replace with an explicit allowlist: `policy.WithOrigins("https://<frontend-host>").AllowCredentials()`.
- Set `RequireHttpsMetadata = true` in production.

---

## 🟠 6. No global exception handling; controllers leak `ex.Message` and don't log

**Files / lines**
- `BackEnd/BackEnd/Program.cs` — no `UseExceptionHandler` / `AddProblemDetails` / exception middleware anywhere.
- `BackEnd/BackEnd/Controllers/InvoiceController.cs:69`, `:123`, `:167`

**Evidence**
```csharp
catch (Exception ex)
{
    return StatusCode(StatusCodes.Status500InternalServerError, new { Error = ex.Message });
}
```
Raw internal messages are returned to the client, and there is **no `ILogger` call** — the failure is never recorded server-side.

**Impact**
Information disclosure (schema/infra hints in error text) plus blind production debugging.

**Remediation**
- Add global exception-handling middleware that logs the full exception (with correlation id) and returns a generic `ProblemDetails` body.
- Remove `ex.Message` from client responses.

---

## 🟠 7. Background bulk-ingestion errors swallowed to `Console.WriteLine`

**File / line:** `BackEnd/BackEnd/Controllers/DatasetController.cs:192-194`

**Evidence**
```csharp
catch (Exception ex)
{
    Console.WriteLine($"Error during bulk ingestion: {ex.Message}");
}
```

**Impact**
A fire-and-forget CSV import that fails (column mapping, SQL timeout, OOM) produces no structured log and no status to the user — invisible in production; users think the upload succeeded.

**Remediation**
- Inject `ILogger<DatasetController>`, log the full exception.
- Persist ingestion status (success/failure/row counts) so the client can observe the outcome.

---

## 🟡 8. `ForecastController` runs the job with no error handling; Nixtla fallback removed

**Files / lines**
- `BackEnd/BackEnd/Controllers/ForecastController.cs:87` `await _forecastingJob.ExecuteAsync(user.CompanyId);` (no try/catch)
- `BackEnd/BackEnd/Infrastructure/Forecasting/NixtlaTimeGptClient.cs` (live client; previous simulation fallback removed)

**Impact**
With no fallback in the Nixtla client and no global handler (#6), a Nixtla outage / bad key surfaces as a bare unhandled 500 with no diagnostic and no partial-result reporting.

**Remediation**
- Wrap the job call, log failures, and return a graceful degraded response.
- Reinstate a fallback (or explicit "forecast unavailable" state) in the Nixtla client.

---

## 🟡 9. Multi-tenancy enforced ad-hoc, not at the data layer

**File / line:** `BackEnd/BackEnd/Repositories/GenericRepository.cs:27-28`

**Evidence**
```csharp
public virtual async Task<IReadOnlyList<T>> GetAllAsync()
    => await _dbSet.ToListAsync();          // no company scope
```

**Impact**
Company isolation depends on every caller remembering to filter. One missed filter (e.g. in an alerts/forecast read path) leaks another tenant's data. This is the root cause that makes #2/#3 easy to introduce.

**Remediation (altitude fix)**
- Add a global EF Core query filter on `CompanyId` (`modelBuilder.Entity<T>().HasQueryFilter(...)`), resolving the current company from a scoped accessor — isolation holds by default.

---

## 🟡 10. Efficiency — full-set materialization, blocking startup, per-call clients

**Files / lines**
- `BackEnd/BackEnd/Controllers/DatasetController.cs:61` — `ToListAsync()` then in-memory `Skip/Take` (client-side pagination over a very large dataset).
- `BackEnd/BackEnd/Controllers/ForecastController.cs:64` — `.Where().ToList()` after materialization (client-side filtering).
- `BackEnd/BackEnd/Services/ForecastingJob.cs:43` — loads aggregated transactions without a tight `CompanyId`/date-range filter.
- `BackEnd/BackEnd/Program.cs:220` — startup blocked on `.Wait()` seeding (`SeedRolesAsync`, `SeedTestUserAsync`, `DatabaseSeeder`).
- `BackEnd/BackEnd/Services/EmailService.cs:32` — `new SmtpClient` per email (no pooling).
- `BackEnd/BackEnd/Configurations/HealthCheckExtensions.cs:23` — `new HttpClient()` per check (no `IHttpClientFactory`).

**Remediation**
- Push `Skip/Take` and `Where` into SQL (before `ToListAsync`).
- Scope `ForecastingJob` queries to company + needed date range.
- Seed asynchronously (or as a startup task) rather than blocking.
- Use `IHttpClientFactory`; reuse SMTP appropriately.

---

## 🟡 11. Silent data loss — CSV fields dropped on import

**Files / lines**
- `BackEnd/BackEnd/Services/TransactionService.cs:33` (mapping of `VendorCustomer` / `Balance` commented out)
- `BackEnd/BackEnd/DTOs/Commands/BankStatementRecord.cs:21` (`VendorCustomer` / `Balance` properties commented out)

**Impact**
CSV uploads that contain `VendorCustomer` and `Balance` columns silently discard those values even though the `Transaction` entity supports them (they are written on update — see #3, lines 112–113 of `TransactionService`). Import and update paths disagree.

**Remediation**
- Confirm intent. If the columns are wanted, restore the DTO properties and the parse/mapping. If not, remove the entity columns to keep the model honest.

---

## ⚪ 12. Redundancy, dead code & repo hygiene

| Issue | Location |
|-------|----------|
| Duplicated LangFlow HTTP-client logic (two implementations that will drift) | `BackEnd/BackEnd/Services/LangFlowOrchestratorClient.cs` vs `BackEnd/BackEnd/Repositories/Scenarios/ScenarioLangFlowOrchestratorClient.cs` |
| Two pagination DTOs, same semantics, different property names | `BackEnd/BackEnd/DTOs/Queries/PagedResult.cs` vs `.../PaginatedResponse.cs` |
| ~218 lines of commented-out legacy `Program.cs` (duplicate DI/CORS/JWT — the `Program.cs:393/410` blocks live here) | `BackEnd/BackEnd/Program.cs:281`+ |
| Build artifacts committed, including secrets | `BackEnd/BackEnd/publish-test/` (`.pdb`, `.deps.json`, `appsettings.Production.json`) |
| Junk/scratch files tracked at repo root | `questions.txt`, `response.txt`, `tmp_login_ahmed.json`, `tmp_register_ahmed.json`, `agent output.txt` |
| Unused service, never registered in DI | `BackEnd/BackEnd/Services/GroqLlmService.cs` |
| DTOs defined inline inside controllers (should live in `DTOs/`) | `Controllers/ScenariosController.cs:322`, `Controllers/ScenarioAgentToolsController.cs:164` |
| Theme-toggle logic copy-pasted across components | `FrontEnd/src/app/components/admin-dashboard/admin-dashboard.ts` & `.../sidebar/sidebar.ts` |
| CSV parser boilerplate duplicated | `Services/BankStatementCsvParser.cs` & `Services/InvoiceCsvParser.cs` |

**Remediation**
- Consolidate the two LangFlow clients behind one interface; pick one pagination DTO.
- Delete the commented-out `Program.cs` block and `GroqLlmService` if truly unused.
- Remove `publish-test/` and root scratch files from tracking; add to `.gitignore`.
- Move inline DTOs to the `DTOs/` folder; extract shared CSV/theme helpers.

---

## Recommended remediation order

1. **Rotate all secrets + the GitHub PAT** (#4) — everything else is moot while keys are public.
2. **Add `[Authorize]` to `ScenariosController` and the webhook controllers; re-enable the webhook secret** (#1, #2).
3. **Add the `CompanyId` ownership check to `UpdateTransactionAsync`** and audit sibling loads (#3).
4. **Lock down CORS to an explicit origin allowlist; enable HTTPS metadata** (#5).
5. **Add global exception middleware with logging; stop returning `ex.Message`** (#6, #7, #8).
6. **Introduce a global `CompanyId` query filter** (#9) — removes the whole class of tenancy bugs.
7. Efficiency, data-loss, and cleanup items (#10–#12) as follow-up.

---

*No source files were modified while producing this report.*
