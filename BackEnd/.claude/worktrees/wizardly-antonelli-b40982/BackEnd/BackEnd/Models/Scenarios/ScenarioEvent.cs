using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models.Scenarios
{
    public enum ScenarioEventType
    {
        Hire = 1,
        InvestmentEquity = 2,
        Event = 3
    }

    public class ScenarioEvent
    {
        [Key]
        public int Id { get; set; }

        public int ScenarioId { get; set; }

        [ForeignKey(nameof(ScenarioId))]
        public Scenario Scenario { get; set; } = null!;

        public ScenarioEventType EventType { get; set; }

        [Required]
        [MaxLength(200)]
        public string Label { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly? EndDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OneTimeAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? RecurringAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? RecurringGrowthPct { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(100)]
        public string? GroupKey { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
