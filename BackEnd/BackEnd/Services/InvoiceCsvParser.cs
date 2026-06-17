using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BackEnd.DTOs.Commands;

namespace BackEnd.Services
{
    public class InvoiceCsvParser : IInvoiceCsvParser
    {
        public List<InvoiceCsvRecord> ParseInvoicesCsv(Stream fileStream)
        {
            using var reader = new StreamReader(fileStream);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null,
                PrepareHeaderForMatch = args => args.Header.ToLower().Replace(" ", "").Replace("_", "")
            };
            using var csv = new CsvReader(reader, config);
            csv.Context.RegisterClassMap<InvoiceCsvMap>();
            return csv.GetRecords<InvoiceCsvRecord>().ToList();
        }
    }
}
