using System;
using System.ComponentModel.DataAnnotations;

namespace BloodDonationApp.Models
{
    public class DonationRecord
    {
        public int Id { get; set; }

        [Required]
        public int DonorId { get; set; }

        public Donor Donor { get; set; } = null!;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Donation Date")]
        public DateTime DonationDate { get; set; }

        [Required]
        [Range(1, 10, ErrorMessage = "Units must be between 1 and 10")]
        public int Units { get; set; }

        [Required]
        [Display(Name = "Blood Type")]
        public string BloodType { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Hospital { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string City { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        // Pre-donation health check (filled for walk-in donations at the blood bank)
        [Display(Name = "Haemoglobin (g/dL)")]
        public double? Hemoglobin { get; set; }

        [Display(Name = "Weight (kg)")]
        public double? WeightKg { get; set; }

        [Display(Name = "Systolic BP (mmHg)")]
        public int? SystolicBp { get; set; }

        [Display(Name = "Diastolic BP (mmHg)")]
        public int? DiastolicBp { get; set; }

        [Required]
        [RegularExpression("^(Completed|Cancelled|Pending)$", ErrorMessage = "Status must be Completed, Cancelled, or Pending")]
        public string Status { get; set; } = "Pending";
    }
}
