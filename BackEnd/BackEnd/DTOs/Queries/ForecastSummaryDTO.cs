namespace BackEnd.DTOs.Queries
{
    public class ForecastDataPointDto
    {
        public DateTime Date { get; set; }
        public decimal Value { get; set; }
    }

    public class ForecastSummaryDTO
    {
        public DateTime ForecastDate { get; set; }
        public decimal Cash30Days { get; set; }
        public decimal Cash60Days { get; set; }
        public decimal Cash90Days { get; set; }
        public decimal Revenue30Days { get; set; }
        public decimal Expense30Days { get; set; }
        public string RiskLevel { get; set; } = string.Empty;
        public string AIExplanation { get; set; } = string.Empty;
        public List<ForecastDataPointDto> HistoricalPoints { get; set; } = new();
        public List<ForecastDataPointDto> PredictedPoints { get; set; } = new();
    }
}
