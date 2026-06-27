using BackEnd.Models;
using BackEnd.Models.ErrorModels;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BackEnd.Context
{
    public class FinSightContext : IdentityDbContext<ApplicationUser>
    {
        public FinSightContext(DbContextOptions<FinSightContext> options) : base(options)
        {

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
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                    .HasOne(u => u.Company)
                    .WithMany(c => c.Users)
                    .HasForeignKey(u => u.CompanyId)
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
        }
    }
}
