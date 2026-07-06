using BackEnd.Models;

namespace BackEnd.Services
{
    public interface ITransactionCategorizer
    {
        (string Category, CostBehavior? CostBehavior) Categorize(TransactionType type, string description, string vendorCustomer, decimal amount);
    }
}
