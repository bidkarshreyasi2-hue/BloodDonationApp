using System;

namespace BloodDonationApp.Helpers
{
    public enum StockStatusLevel
    {
        Critical,
        Low,
        Good
    }

    public record StockStatusInfo(
        StockStatusLevel Level,
        string Label,
        string BadgeClass,
        string TextClass,
        string BgLight,
        string BorderClass,
        string ProgressColor
    );

    public static class BloodStockHelper
    {
        /// <summary>
        /// Shared stock status determination across public and administrative views:
        /// Critical: below 5 units
        /// Low: 5 to 15 units (inclusive)
        /// Good: above 15 units
        /// </summary>
        public static StockStatusInfo GetStockStatus(int units)
        {
            if (units < 5)
            {
                return new StockStatusInfo(
                    StockStatusLevel.Critical,
                    "Critical Stock",
                    "bg-danger text-white",
                    "text-danger",
                    "#FFF5F5",
                    "border-danger border-opacity-20",
                    "bg-danger"
                );
            }
            if (units <= 15)
            {
                return new StockStatusInfo(
                    StockStatusLevel.Low,
                    "Low Stock",
                    "bg-warning text-dark",
                    "text-warning-emphasis",
                    "#FFFDF0",
                    "border-warning border-opacity-20",
                    "bg-warning"
                );
            }
            return new StockStatusInfo(
                StockStatusLevel.Good,
                "Good Standing",
                "bg-success text-white",
                "text-success",
                "#F4FAF6",
                "border-success border-opacity-20",
                "bg-success"
            );
        }

        /// <summary>
        /// Computes accessible human-readable relative time string, e.g. 'Updated 5 min ago'
        /// </summary>
        public static string GetRelativeTime(DateTime dateTime)
        {
            var now = DateTime.UtcNow;
            var dt = dateTime.Kind == DateTimeKind.Utc ? dateTime : dateTime.ToUniversalTime();
            var diff = now - dt;

            if (diff.TotalSeconds < 0 || diff.TotalSeconds < 45)
            {
                return "Updated just now";
            }
            if (diff.TotalMinutes < 60)
            {
                int minutes = Math.Max(1, (int)diff.TotalMinutes);
                return minutes == 1 ? "Updated 1 min ago" : $"Updated {minutes} min ago";
            }
            if (diff.TotalHours < 24)
            {
                int hours = (int)diff.TotalHours;
                return hours == 1 ? "Updated 1 hour ago" : $"Updated {hours} hours ago";
            }
            int days = (int)diff.TotalDays;
            return days == 1 ? "Updated 1 day ago" : $"Updated {days} days ago";
        }
    }
}
