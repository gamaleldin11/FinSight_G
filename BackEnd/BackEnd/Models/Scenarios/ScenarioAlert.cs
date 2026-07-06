using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models.Scenarios
{
    public enum ScenarioAlertType
    {
        ThresholdBreach = 1,
        TrendDownward = 2
    }

    public enum ScenarioAlertSeverity
    {
        Medium = 1,
        High = 2,
        Critical = 3
    }

    public class ScenarioAlert
    {
        [Key]
        public int Id { get; set; }

        public int ScenarioResultId { get; set; }

        [ForeignKey(nameof(ScenarioResultId))]
        public ScenarioResult ScenarioResult { get; set; } = null!;

        public ScenarioAlertType AlertType { get; set; }

        public ScenarioAlertSeverity Severity { get; set; }

        [Required]
        [MaxLength(500)]
        public string Message { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string SuggestedAction { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
