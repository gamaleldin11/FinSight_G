using BackEnd.Models;

namespace BackEnd.DTOs.Commands
{
    public class TransactionCsvDto
    {
        public DateTime Date { get; set; }

        public decimal Amount { get; set; }

        public TransactionType Type { get; set; }

        public string Category { get; set; }

        public string Description { get; set; }

        public string VendorCustomer { get; set; }
        public decimal Balance { get; set; }
    }
}
