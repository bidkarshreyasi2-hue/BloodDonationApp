using System;

namespace BloodDonationApp.Models
{
    public enum UnitStatus { Quarantine, Available, Reserved, Issued, Expired, Discarded }

    public class BloodUnit
    {
        public int Id { get; set; }
        public int DonationRecordId { get; set; }
        public int? RequestId { get; set; }
        public string BloodType { get; set; } = string.Empty;
        public DateTime CollectedOn { get; set; }
        public DateTime ExpiresOn { get; set; }
        public UnitStatus Status { get; set; } = UnitStatus.Quarantine;
    }
}
