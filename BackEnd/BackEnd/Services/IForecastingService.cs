using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BackEnd.Services
{
    public class ForecastPoint
    {
        public DateTime Date { get; set; }
        public decimal Value { get; set; }
    }

    public class ForecastRequest
    {
        public List<decimal> Values { get; set; } = new();
        public List<DateTime> Timestamps { get; set; } = new();
        public int Horizon { get; set; } = 90;
        public string Frequency { get; set; } = "D"; // D = Daily, M = Monthly, etc.
    }

    public interface IForecastingService
    {
        Task<List<ForecastPoint>> GenerateForecastAsync(ForecastRequest request);
    }
}
