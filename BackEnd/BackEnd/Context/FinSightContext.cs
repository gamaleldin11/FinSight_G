using BackEnd.Models;
using BackEnd.Models.ErrorModels;
using BackEnd.Models.Scenarios;
using BackEnd.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Context
{
    public class FinSightContext : IdentityDbContext<ApplicationUser>
    {
        private readonly ITenantService _tenant;

        public FinSightContext(DbContextOptions<FinSightContext> options, ITenantService tenant) : base(options)
        {
            _tenant = tenant;
        }
        public DbSet<Company> Companies { get; set; }

        public DbSet<Transaction> Transactions { get; set; }

        public DbSet<Forecast> Forecasts { get; set; }

        public DbSet<Alert> Alerts { get; set; }

        public DbSet<ChatHistory> ChatHistories { get; set; }
        public DbSet<ErrorLog> ErrorLogs { get; set; }
        public DbSet<InvoiceBill> InvoiceBills { get; set; }
        public DbSet<ForecastDataPoint> ForecastDataPoints { get; set; }
        public DbSet<DatasetTransaction> DatasetTransactions { get; set; }
        public DbSet<DailyAggregatedTransaction> DailyAggregatedTransactions { get; set; }

        // Scenario Simulator Tables
        public DbSet<Scenario> Scenarios { get; set; }
        public DbSet<ScenarioEvent> ScenarioEvents { get; set; }
        public DbSet<ScenarioForecast> ScenarioForecasts { get; set; }
        public DbSet<ScenarioResult> ScenarioResults { get; set; }
        public DbSet<ScenarioAlert> ScenarioAlerts { get; set; }

        // Customer Support
        public DbSet<SupportTicket> SupportTickets { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ── Global multi-tenant query filters ───────────────────────────────────────
            // Every tenant-scoped query is silently constrained to the current company.
            // Bypassed when there is no tenant to enforce (Admin, background jobs, webhook
            // agents, design-time) — those paths use IgnoreQueryFilters() or run unenforced.
            // NOTE: ApplicationUser and Company are intentionally NOT filtered (Identity/UserManager
            // lookups, login, registration and admin CRUD must see across companies).
            builder.Entity<Transaction>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<Forecast>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<Alert>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<ChatHistory>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<InvoiceBill>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<DailyAggregatedTransaction>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);
            builder.Entity<Scenario>().HasQueryFilter(e => !_tenant.EnforceTenant || e.CompanyId == _tenant.CompanyId);

            // Child entities have no CompanyId of their own; they inherit the tenant scope
            // through their required parent. EF Core requires the filter on the dependent to
            // match the principal's, otherwise a filtered-out parent could surface orphaned
            // children (warning EF10622). Mirror the parent filter via the navigation.
            builder.Entity<ForecastDataPoint>().HasQueryFilter(e => !_tenant.EnforceTenant || e.Forecast.CompanyId == _tenant.CompanyId);
            builder.Entity<ScenarioEvent>().HasQueryFilter(e => !_tenant.EnforceTenant || e.Scenario.CompanyId == _tenant.CompanyId);
            builder.Entity<ScenarioForecast>().HasQueryFilter(e => !_tenant.EnforceTenant || e.Scenario.CompanyId == _tenant.CompanyId);
            builder.Entity<ScenarioResult>().HasQueryFilter(e => !_tenant.EnforceTenant || e.Scenario.CompanyId == _tenant.CompanyId);
            // ScenarioAlert sits one level deeper (ScenarioResult → Scenario), so it reaches the
            // tenant through two navigations. Adding a filter to ScenarioResult made it a filtered
            // parent, which is why EF then flagged this child too (EF10622).
            builder.Entity<ScenarioAlert>().HasQueryFilter(e => !_tenant.EnforceTenant || e.ScenarioResult.Scenario.CompanyId == _tenant.CompanyId);

            builder.Entity<DailyAggregatedTransaction>()
                .HasIndex(d => new { d.CompanyId, d.Date });

            builder.Entity<ApplicationUser>()
                    .HasOne(u => u.Company)
                    .WithMany(c => c.Users)
                    .HasForeignKey(u => u.CompanyId)
                    .OnDelete(DeleteBehavior.NoAction);

            // SupportTicket → ApplicationUser (NO cascade to avoid multiple paths)
            builder.Entity<SupportTicket>()
                .HasOne(st => st.User)
                .WithMany()
                .HasForeignKey(st => st.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ChatHistory>()
                .HasOne(ch => ch.Company)
                .WithMany(c => c.ChatHistories)
                .HasForeignKey(ch => ch.CompanyId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ChatHistory>()
                .HasOne(ch => ch.CreatedByUser)
                .WithMany(u => u.ChatHistories)
                .HasForeignKey(ch => ch.CreatedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<InvoiceBill>()
                .HasOne(ib => ib.Company)
                .WithMany(c => c.InvoiceBills)
                .HasForeignKey(ib => ib.CompanyId)
                .OnDelete(DeleteBehavior.NoAction);

            // Scenario Configurations
            builder.Entity<Scenario>(entity =>
            {
                entity.Property(s => s.ScenarioType).HasConversion<int>();
                entity.Property(s => s.Status).HasConversion<int>();
            });

            // ScenarioEvent Configurations
            builder.Entity<ScenarioEvent>(entity =>
            {
                entity.Property(se => se.EventType).HasConversion<int>();
                
                entity.HasIndex(se => se.ScenarioId);
                entity.HasIndex(se => se.GroupKey);

                entity.HasOne(se => se.Scenario)
                    .WithMany(s => s.Events)
                    .HasForeignKey(se => se.ScenarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ScenarioForecast Configurations
            builder.Entity<ScenarioForecast>(entity =>
            {
                entity.HasIndex(sf => sf.ScenarioId);

                entity.HasOne(sf => sf.Scenario)
                    .WithMany()
                    .HasForeignKey(sf => sf.ScenarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ScenarioResult Configurations
            builder.Entity<ScenarioResult>(entity =>
            {
                entity.HasIndex(sr => sr.ScenarioId);
                entity.HasIndex(sr => sr.ScenarioForecastId);

                entity.HasOne(sr => sr.Scenario)
                    .WithMany()
                    .HasForeignKey(sr => sr.ScenarioId)
                    .OnDelete(DeleteBehavior.NoAction); // Avoid multiple cascade paths in SQL Server

                entity.HasOne(sr => sr.ScenarioForecast)
                    .WithMany()
                    .HasForeignKey(sr => sr.ScenarioForecastId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ScenarioAlert Configurations
            builder.Entity<ScenarioAlert>(entity =>
            {
                entity.Property(sa => sa.AlertType).HasConversion<int>();
                entity.Property(sa => sa.Severity).HasConversion<int>();

                entity.HasIndex(sa => sa.ScenarioResultId);
                entity.HasIndex(sa => sa.Severity);

                entity.HasOne(sa => sa.ScenarioResult)
                    .WithMany(sr => sr.Alerts)
                    .HasForeignKey(sa => sa.ScenarioResultId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
