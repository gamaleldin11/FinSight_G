using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models.Scenarios
{
    public enum ScenarioType
    {
        Hire = 1,
        Investor = 2,
        Event = 3,
        Mixed = 4
    }

    public enum ScenarioStatus
    {
        Draft = 0,
        Simulated = 1,
        Applied = 2,
        Rejected = 3
    }

    public class Scenario
    {
        [Key]
        public int Id { get; set; }

        // Tenant scope — which company owns this scenario. Nullable for legacy rows.
        public int? CompanyId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public ScenarioType ScenarioType { get; set; }

        public ScenarioStatus Status { get; set; } = ScenarioStatus.Draft;

        public int HorizonDays { get; set; } = 90;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public List<ScenarioEvent> Events { get; set; } = new List<ScenarioEvent>();
    }
}
