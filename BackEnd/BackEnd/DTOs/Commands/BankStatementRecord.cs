using BackEnd.Models;
using System;

namespace BackEnd.DTOs.Commands
{
    /// <summary>
    /// DTO representing a single record parsed from a bank statement CSV.
    /// </summary>
    public class BankStatementRecord
    {
        public DateTime Date { get; set; }

        public decimal Amount { get; set; }

        public TransactionType Type { get; set; }

        public string Category { get; set; }

        public string Description { get; set; }

        // public string VendorCustomer { get; set; }
        // public decimal Balance { get; set; }
    }
}
