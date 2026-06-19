using System.Collections.Generic;
using System.IO;

namespace BackEnd.Services
{
    /// <summary>
    /// Generic interface for parsing CSV files, following the Open/Closed Principle.
    /// This allows us to add new parsers without modifying existing code.
    /// </summary>
    /// <typeparam name="T">The type of the record returned by the parser.</typeparam>
    public interface ICsvParserService<T>
    {
        /// <summary>
        /// Parses a CSV file stream into a list of records.
        /// </summary>
        /// <param name="fileStream">The CSV file stream to parse.</param>
        /// <returns>A list of strongly-typed records parsed from the CSV.</returns>
        List<T> ParseCsv(Stream fileStream);
    }
}
