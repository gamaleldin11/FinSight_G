namespace BackEnd.DTOs.Queries
{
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
    }
}
