using System;

namespace BackEnd.DTOs.Queries
{
    /// <summary>
    /// Query payload to request a Cash Flow Aggregation for forecasting.
    /// </summary>
    public class GetForecastInputQuery
    {
        public int CompanyId { get; set; }
        public DateTime HistoricalStartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int HorizonDays { get; set; } = 90;
        public string Frequency { get; set; } = "D";
    }
}
