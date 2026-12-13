using System;

namespace BloodDonationApp.Models
{
    /// <summary>Result of the five transfusion-transmissible infection (TTI) tests for one blood bag. True = positive.</summary>
    public class TtiResult
    {
        public int Id { get; set; }
        public int BloodUnitId { get; set; }
        public bool Hiv { get; set; }
        public bool Hbsag { get; set; }
        public bool Hcv { get; set; }
        public bool Syphilis { get; set; }
        public bool Malaria { get; set; }
        public DateTime TestedOn { get; set; } = DateTime.Now;
    }
}
