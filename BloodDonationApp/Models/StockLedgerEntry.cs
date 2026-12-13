using System;

namespace BloodDonationApp.Models
{
    /// <summary>One row per change of a blood bag's status: what changed, when and why.</summary>
    public class StockLedgerEntry
    {
        public int Id { get; set; }
        public int BloodUnitId { get; set; }
        public string BloodType { get; set; } = string.Empty;
        public string FromStatus { get; set; } = "-";
        public string ToStatus { get; set; } = string.Empty;
        public int? RequestId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
