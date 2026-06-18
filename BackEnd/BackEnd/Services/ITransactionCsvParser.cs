using BackEnd.DTOs.Commands;

namespace BackEnd.Services
{
    public interface ITransactionCsvParser
    {
        List<TransactionCsvDto> ParseTransactionsCsv(Stream stream);
    }
}
