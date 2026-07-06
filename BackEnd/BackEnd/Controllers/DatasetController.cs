using System.Globalization;
using BackEnd.Context;
using BackEnd.Models;
using CsvHelper;
using CsvHelper.Configuration;
using BackEnd.DTOs.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Hangfire;
using BackEnd.Services;
using System.Data;

namespace BackEnd.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class DatasetController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly IConfiguration _configuration;
        private readonly ForecastingJob _forecastingJob;
        private readonly ILogger<DatasetController> _logger;

        public DatasetController(FinSightContext context, IConfiguration configuration, ForecastingJob forecastingJob, ILogger<DatasetController> logger)
        {
            _context = context;
            _configuration = configuration;
            _forecastingJob = forecastingJob;
            _logger = logger;
        }

        [HttpGet("transactions")]
        public async Task<IActionResult> GetTransactions([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 100)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 100;
            if (pageSize > 1000) pageSize = 1000;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _context.Users.FindAsync(userId);
            if (user?.CompanyId == null)
            {
                return Ok(new
                {
                    TotalRecords = 0,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalPages = 0,
                    Data = Array.Empty<DailyAggregatedTransaction>()
                });
            }

            // Monthly-bucketed aggregates for the caller's company (auto-scoped by the tenant
            // query filter). Counting and paging are pushed into SQL rather than materializing
            // the whole set and slicing in memory.
            // Project to the year/month keys so ordering and paging stay translatable to SQL;
            // EF Core can't build a DateTime from int components server-side, so that projection
            // happens client-side after the page is materialized.
            var monthlyQuery = _context.DailyAggregatedTransactions
                .GroupBy(t => new { t.Date.Year, t.Date.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    NetCashFlow = g.Sum(t => t.NetCashFlow),
                    TotalRevenue = g.Sum(t => t.TotalRevenue),
                    TotalExpense = g.Sum(t => t.TotalExpense)
                });

            var totalRecords = await monthlyQuery.CountAsync();
            var page = await monthlyQuery
                .OrderByDescending(g => g.Year)
                .ThenByDescending(g => g.Month)
                .Skip(Math.Max(0, (pageNumber - 1) * pageSize))
                .Take(pageSize)
                .ToListAsync();

            var records = page
                .Select(g => new DailyAggregatedTransaction
                {
                    Date = new DateTime(g.Year, g.Month, 1),
                    NetCashFlow = g.NetCashFlow,
                    TotalRevenue = g.TotalRevenue,
                    TotalExpense = g.TotalExpense
                })
                .ToList();

            return Ok(new
            {
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = Math.Min(pageSize, records.Count),
                TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize),
                Data = records
            });
        }

        [Authorize(Roles = "Owner")]
        [HttpPost("ingest")]
        public async Task<IActionResult> IngestDataset()
        {
            var filePath = @"E:\Grad\datasets\transactions_data.csv";
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound($"File not found at {filePath}");
            }

            var connectionString = _configuration.GetConnectionString("default");

            // We use a background task so we don't block the HTTP request, as 1.2GB will take a minute
            _ = Task.Run(async () =>
            {
                try
                {
                    using var reader = new StreamReader(filePath);
                    var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                    {
                        HasHeaderRecord = true,
                        MissingFieldFound = null,
                        HeaderValidated = null
                    };

                    using var csv = new CsvReader(reader, config);

                    using var connection = new SqlConnection(connectionString);
                    await connection.OpenAsync();

                    using var bulkCopy = new SqlBulkCopy(connection)
                    {
                        DestinationTableName = "DatasetTransactions",
                        BatchSize = 100000,
                        BulkCopyTimeout = 600
                    };

                    // Map columns (DataTable Column to DB Column)
                    bulkCopy.ColumnMappings.Add("Id", "Id");
                    bulkCopy.ColumnMappings.Add("Date", "Date");
                    bulkCopy.ColumnMappings.Add("ClientId", "ClientId");
                    bulkCopy.ColumnMappings.Add("CardId", "CardId");
                    bulkCopy.ColumnMappings.Add("Amount", "Amount");
                    bulkCopy.ColumnMappings.Add("UseChip", "UseChip");
                    bulkCopy.ColumnMappings.Add("MerchantId", "MerchantId");
                    bulkCopy.ColumnMappings.Add("MerchantCity", "MerchantCity");
                    bulkCopy.ColumnMappings.Add("MerchantState", "MerchantState");
                    bulkCopy.ColumnMappings.Add("Zip", "Zip");
                    bulkCopy.ColumnMappings.Add("Mcc", "Mcc");
                    bulkCopy.ColumnMappings.Add("Errors", "Errors");

                    using var dataTable = new DataTable();
                    dataTable.Columns.Add("Id", typeof(long));
                    dataTable.Columns.Add("Date", typeof(DateTime));
                    dataTable.Columns.Add("ClientId", typeof(int));
                    dataTable.Columns.Add("CardId", typeof(int));
                    dataTable.Columns.Add("Amount", typeof(decimal));
                    dataTable.Columns.Add("UseChip", typeof(string));
                    dataTable.Columns.Add("MerchantId", typeof(int));
                    dataTable.Columns.Add("MerchantCity", typeof(string));
                    dataTable.Columns.Add("MerchantState", typeof(string));
                    dataTable.Columns.Add("Zip", typeof(string));
                    dataTable.Columns.Add("Mcc", typeof(int));
                    dataTable.Columns.Add("Errors", typeof(string));

                    csv.Read();
                    csv.ReadHeader();

                    int rowCount = 0;
                    while (csv.Read())
                    {
                        var amountStr = csv.GetField<string>("amount")?.Replace("$", "").Trim() ?? "0";
                        if (!decimal.TryParse(amountStr, out var amount)) amount = 0;

                        var dateStr = csv.GetField<string>("date");
                        if (!DateTime.TryParse(dateStr, out var date)) date = DateTime.MinValue;

                        dataTable.Rows.Add(
                            csv.GetField<long>("id"),
                            date,
                            csv.GetField<int>("client_id"),
                            csv.GetField<int>("card_id"),
                            amount,
                            csv.GetField<string>("use_chip") ?? string.Empty,
                            csv.GetField<int>("merchant_id"),
                            csv.GetField<string>("merchant_city") ?? string.Empty,
                            csv.GetField<string>("merchant_state") ?? string.Empty,
                            csv.GetField<string>("zip") ?? string.Empty,
                            csv.GetField<int>("mcc"),
                            csv.GetField<string>("errors") ?? string.Empty
                        );

                        rowCount++;

                        if (rowCount % 100000 == 0)
                        {
                            await bulkCopy.WriteToServerAsync(dataTable);
                            dataTable.Clear();
                        }
                    }

                    if (dataTable.Rows.Count > 0)
                    {
                        await bulkCopy.WriteToServerAsync(dataTable);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during background bulk dataset ingestion.");
                }
            });

            return Accepted(new { Message = "Ingestion started in the background." });
        }
        [Authorize(Roles = "Owner")]
        [HttpPost("compress")]
        public async Task<IActionResult> CompressDataset()
        {
            // 1. Get Min and Max dates
            var minDate = await _context.DatasetTransactions.MinAsync(t => (DateTime?)t.Date);
            var maxDate = await _context.DatasetTransactions.MaxAsync(t => (DateTime?)t.Date);

            if (minDate == null || maxDate == null)
                return BadRequest("Dataset is empty.");

            // 2. Calculate the 30% Pivot Date
            var totalDays = (maxDate.Value - minDate.Value).TotalDays;
            var pivotDays = (int)(totalDays * 0.3);
            var pivotDate = minDate.Value.AddDays(pivotDays);

            // 3. Calculate offset from Real Today
            var timeOffsetDays = (int)(DateTime.Today - pivotDate.Date).TotalDays;

            // 4. Execute the mega-aggregation query in SQL Server.
            // Builds the TEMPLATE company's (789) daily aggregates from the reference dataset.
            // Scoped to CompanyId 789 so it never wipes other tenants' per-company aggregates.
            const int templateCompanyId = 789;
            var sql = $@"
                DELETE FROM DailyAggregatedTransactions WHERE CompanyId = {templateCompanyId};

                INSERT INTO DailyAggregatedTransactions (CompanyId, Date, NetCashFlow, TotalRevenue, TotalExpense)
                SELECT
                    {templateCompanyId},
                    DATEADD(DAY, {timeOffsetDays}, CAST(Date AS DATE)),
                    SUM(Amount),
                    SUM(CASE WHEN Amount > 0 THEN Amount ELSE 0 END),
                    SUM(CASE WHEN Amount < 0 THEN Amount ELSE 0 END)
                FROM DatasetTransactions
                GROUP BY CAST(Date AS DATE)
            ";

            await _context.Database.ExecuteSqlRawAsync(sql);

            return Ok(new
            {
                Message = "Dataset compressed and time-shifted successfully.",
                TotalDaysCompressed = totalDays,
                PivotDateOriginal = pivotDate,
                DaysShifted = timeOffsetDays
            });
        }
        [Authorize(Roles = "Owner")] // demo clock control is an Owner action
        [HttpPost("advance-time")]
        public async Task<IActionResult> AdvanceTime([FromQuery] int days = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            var company = await _context.Companies.FindAsync(user.CompanyId);
            if (company == null) return NotFound("Company not found");

            // Advance the time
            company.SimulatedToday = (company.SimulatedToday ?? DateTime.Today).AddDays(days);
            await _context.SaveChangesAsync();

            // Run the forecasting job synchronously for the demo so the frontend immediately gets the new forecast
            await _forecastingJob.ExecuteAsync(company.CompanyId);

            return Ok(new { Message = $"Time advanced {days} days successfully. Forecasting job executed.", NewDate = company.SimulatedToday });
        }
    }
}
