using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models.Scenarios
{
    public class ScenarioResult
    {
        [Key]
        public int Id { get; set; }

        public int ScenarioForecastId { get; set; }

        [ForeignKey(nameof(ScenarioForecastId))]
        public ScenarioForecast ScenarioForecast { get; set; } = null!;

        public int ScenarioId { get; set; }

        [ForeignKey(nameof(ScenarioId))]
        public Scenario Scenario { get; set; } = null!;

        [Required]
        [MaxLength(1000)]
        public string AIExplanation { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public List<ScenarioAlert> Alerts { get; set; } = new List<ScenarioAlert>();
    }
}
