using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class DailyAggregatedTransaction
    {
        [Key]
        public int Id { get; set; }

        // Tenant scope. Nullable to allow the migration to backfill existing (pre-tenant) rows.
        public int? CompanyId { get; set; }

        public DateTime Date { get; set; }
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal NetCashFlow { get; set; }
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalRevenue { get; set; }
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalExpense { get; set; }
    }
}
