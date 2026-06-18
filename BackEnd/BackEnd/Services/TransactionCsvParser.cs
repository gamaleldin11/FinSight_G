using BackEnd.DTOs.Commands;
using CsvHelper;
using System.Globalization;

namespace BackEnd.Services
{
    public class TransactionCsvParser : ITransactionCsvParser
    {
        public List<TransactionCsvDto> ParseTransactionsCsv(Stream stream)
        {
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            csv.Context.RegisterClassMap<TransactionCsvMap>();

            return csv.GetRecords<TransactionCsvDto>().ToList();
        }
    }
}
