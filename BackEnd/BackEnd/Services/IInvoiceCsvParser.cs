using BackEnd.DTOs.Commands;
using System.Collections.Generic;
using System.IO;

namespace BackEnd.Services
{
    public interface IInvoiceCsvParser
    {
        List<InvoiceCsvRecord> ParseInvoicesCsv(Stream fileStream);
    }
}
