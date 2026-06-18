namespace BackEnd.Models
{
    public enum TransactionType:byte
    {
        Revenue = 1,
        Expense = 2
    }
    public enum RiskLevel:byte
    {
        Low = 1,
        Medium = 2,
        High = 3
    }
    public enum AlertType
    {
        Anomaly = 1,
        LowCash = 2,
        TrendReversal = 3
    }
    public enum AlertSeverity
    {
        Info = 1,
        Warning = 2,
        Critical = 3
    }
    public enum CostBehavior : byte
    {
        Fixed = 1,
        Variable = 2
    }
}
