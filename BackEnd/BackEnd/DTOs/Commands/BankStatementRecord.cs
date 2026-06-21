using System;

namespace BackEnd.DTOs.Commands
{
    /// <summary>
    /// DTO representing a single record parsed from a bank statement CSV.
    /// </summary>
    public class BankStatementRecord
    {
        public DateTime Date { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Balance { get; set; } = string.Empty;
    }
}
