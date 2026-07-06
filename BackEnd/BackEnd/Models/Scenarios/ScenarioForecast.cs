using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models.Scenarios
{
    public class ScenarioForecast
    {
        [Key]
        public int Id { get; set; }

        public int ScenarioId { get; set; }

        [ForeignKey(nameof(ScenarioId))]
        public Scenario Scenario { get; set; } = null!;

        public int? BaseForecastId { get; set; }

        [Required]
        public string DailyBalancesJson { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
