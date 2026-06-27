using System;
using System.ComponentModel.DataAnnotations;

namespace BackEnd.Models
{
    public class DailyAggregatedTransaction
    {
        [Key]
        public int Id { get; set; }
        
        public DateTime Date { get; set; }
        
        public decimal NetCashFlow { get; set; }
        
        public decimal TotalRevenue { get; set; }
        
        public decimal TotalExpense { get; set; }
    }
}
