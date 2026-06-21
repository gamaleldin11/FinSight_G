using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BackEnd.DTOs.Commands;

namespace BackEnd.Services
{
    /// <summary>
    /// Parses Bank Statement CSV files using the generic ICsvParserService interface.
    /// </summary>
    public class BankStatementCsvParser : ICsvParserService<BankStatementRecord>
    {
        public List<BankStatementRecord> ParseCsv(Stream fileStream)
        {
            using var reader = new StreamReader(fileStream);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null,
                PrepareHeaderForMatch = args => args.Header.ToLower().Replace(" ", "").Replace("_", "")
            };
            using var csv = new CsvReader(reader, config);

            //register the map
            csv.Context.RegisterClassMap<TransactionCsvMap>();
            return csv.GetRecords<BankStatementRecord>().ToList();
        }
    }
}
