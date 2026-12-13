using System;
using System.Collections.Generic;
using BloodDonationApp.Models;

namespace BloodDonationApp.Helpers
{
    /// <summary>Pre-donation health check (haemoglobin, weight, blood pressure).</summary>
    public static class DonorScreening
    {
        public const double MinHemoglobin = 12.5;   // g/dL
        public const double MinWeightKg = 45;
        public const int MinSystolic = 100, MaxSystolic = 180;
        public const int MinDiastolic = 50, MaxDiastolic = 100;

        /// <summary>Returns one (field, message) pair for every value that is missing or outside the allowed range.</summary>
        public static List<(string Field, string Message)> Check(double? hemoglobin, double? weightKg, int? systolic, int? diastolic)
        {
            var errors = new List<(string, string)>();

            if (hemoglobin is null) errors.Add((nameof(DonationRecord.Hemoglobin), "Enter the haemoglobin value."));
            else if (hemoglobin < MinHemoglobin) errors.Add((nameof(DonationRecord.Hemoglobin), $"Haemoglobin must be at least {MinHemoglobin} g/dL."));

            if (weightKg is null) errors.Add((nameof(DonationRecord.WeightKg), "Enter the donor's weight."));
            else if (weightKg < MinWeightKg) errors.Add((nameof(DonationRecord.WeightKg), $"Weight must be at least {MinWeightKg} kg."));

            if (systolic is null) errors.Add((nameof(DonationRecord.SystolicBp), "Enter the systolic blood pressure."));
            else if (systolic < MinSystolic || systolic > MaxSystolic) errors.Add((nameof(DonationRecord.SystolicBp), $"Systolic pressure must be {MinSystolic} to {MaxSystolic} mmHg."));

            if (diastolic is null) errors.Add((nameof(DonationRecord.DiastolicBp), "Enter the diastolic blood pressure."));
            else if (diastolic < MinDiastolic || diastolic > MaxDiastolic) errors.Add((nameof(DonationRecord.DiastolicBp), $"Diastolic pressure must be {MinDiastolic} to {MaxDiastolic} mmHg."));

            return errors;
        }
    }

    /// <summary>Decision rule for TTI screening: any positive test discards the bag.</summary>
    public static class TtiRules
    {
        public static List<string> PositiveTests(bool hiv, bool hbsag, bool hcv, bool syphilis, bool malaria)
        {
            var list = new List<string>();
            if (hiv) list.Add("HIV");
            if (hbsag) list.Add("HBsAg");
            if (hcv) list.Add("HCV");
            if (syphilis) list.Add("Syphilis");
            if (malaria) list.Add("Malaria");
            return list;
        }

        public static UnitStatus Decide(IReadOnlyCollection<string> positives)
            => positives.Count == 0 ? UnitStatus.Available : UnitStatus.Discarded;

        public static string Reason(IReadOnlyCollection<string> positives)
            => positives.Count == 0
                ? "TTI negative: HIV, HBsAg, HCV, syphilis and malaria all negative"
                : "TTI positive (" + string.Join(", ", positives) + "): bag discarded";
    }
}
