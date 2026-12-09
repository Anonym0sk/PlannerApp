using System;

namespace PlannerApp
{
    public class Event
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string Name { get; set => field = value ?? ""; } = "";
        public string Category { get; set => field = value ?? ""; } = "";
        public string Description { get; set => field = value ?? ""; } = "";
        public string Notes { get; set => field = value ?? ""; } = "";
        public DateTime Start { get; set; } = DateTime.Now;
        public DateTime? End { get; set; } = null;
        public bool IsAllDay { get; set; }
    }
}