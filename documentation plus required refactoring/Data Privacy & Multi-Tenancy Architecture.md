# Data Privacy & Multi-Tenancy Architecture

## The Current Situation
Right now, your backend relies entirely on **"Developer Discipline."** 
When a new user registers as an "Owner", the `AccountController` correctly generates a new, unique `Company` record for them and copies template transactions into it so they have dummy data to play with. **This registration logic is actually very good!**

**However, the fatal flaw is how data is retrieved:**
Currently, to ensure a user only sees their own company's transactions, every single endpoint in your controllers must manually include a `Where(t => t.CompanyId == user.CompanyId)` clause.
If a developer creates a new endpoint tomorrow and accidentally forgets to type that `.Where()` clause, **User A will suddenly be able to download User B's highly sensitive financial transactions!** This is completely unacceptable for a production-grade financial SaaS application.

## The Optimal Solution (Production Standard)
The industry standard for solving this in `.NET` is to implement **Entity Framework Core Global Query Filters**. 
Instead of relying on developers to filter data manually in the controllers, we push the security rule down to the very core of the database engine (`FinSightContext`). We inject a "Tenant Service" into the database context that automatically knows who the current logged-in user is. 
Every time *any* query is run (e.g., `_context.Transactions.ToList()`), the database engine intercepts it and silently appends `WHERE CompanyId = @CurrentUserCompanyId` under the hood. It becomes literally impossible for a normal web request to accidentally fetch another company's data.

---

# Implementation Plan

## User Review Required
> [!IMPORTANT]
> Background jobs (like Hangfire's `ForecastingJob`) don't have an active logged-in user! To ensure they can still loop through all companies to generate nightly forecasts, I will strictly configure the background jobs to use `.IgnoreQueryFilters()`. This gives the background system "God Mode" while keeping regular API endpoints completely locked down.

## Proposed Changes

### 1. Introduce `ITenantService`
- Create `Services/TenantService.cs` (and its interface).
- This service will inspect the active HTTP Request, extract the JWT token, and resolve the `CompanyId` of the current logged-in user.

### 2. Update `FinSightContext.cs` (The Core Security Layer)
- Inject the `ITenantService` directly into the `FinSightContext`.
- Inside `OnModelCreating`, loop through all tables that contain a `CompanyId` (like `Transactions`, `Forecasts`, `InvoiceBills`, etc.).
- Apply a Global Query Filter to all of them: `builder.Entity<T>().HasQueryFilter(e => e.CompanyId == _tenantService.CompanyId)`.

### 3. Update Hangfire Jobs (God Mode)
- Update `ForecastingJob.cs` to append `.IgnoreQueryFilters()` to its database queries so that it can still see all companies and run the nightly batch processes without being blocked by the new security layer.

## Verification Plan
1. We will verify that standard endpoints (like fetching transactions) still work perfectly for the logged-in user without manually specifying the `CompanyId`.
2. We will verify that background jobs run successfully by ignoring the filters.
