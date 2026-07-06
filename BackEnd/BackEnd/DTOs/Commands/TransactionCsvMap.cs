using CsvHelper.Configuration;

namespace BackEnd.DTOs.Commands
{
    public sealed class TransactionCsvMap : ClassMap<BankStatementRecord>
    {
        public TransactionCsvMap()
        {
            Map(x => x.Date).Name("Date");
            Map(x => x.Amount).Name("Amount", "amount", "value", "total");
            Map(x => x.Type).Name("Type", "transaction_type");
            Map(x => x.Category).Name("Category");
            Map(x => x.Description).Name("Description");
            //Map(x => x.VendorCustomer).Name("VendorCustomer", "vendor_customer", "client", "customer", "vendor");
            //Map(x => x.Balance).Name("Balance", "Current Balance");
        }
    }
}
