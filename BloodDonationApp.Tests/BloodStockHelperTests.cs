using System;
using BloodDonationApp.Helpers;
using Xunit;

namespace BloodDonationApp.Tests
{
    public class BloodStockHelperTests
    {
        [Theory]
        [InlineData(0, StockStatusLevel.Critical, "Critical Stock", "bg-danger text-white")]
        [InlineData(4, StockStatusLevel.Critical, "Critical Stock", "bg-danger text-white")]
        [InlineData(5, StockStatusLevel.Low, "Low Stock", "bg-warning text-dark")]
        [InlineData(10, StockStatusLevel.Low, "Low Stock", "bg-warning text-dark")]
        [InlineData(15, StockStatusLevel.Low, "Low Stock", "bg-warning text-dark")]
        [InlineData(16, StockStatusLevel.Good, "Good Standing", "bg-success text-white")]
        [InlineData(50, StockStatusLevel.Good, "Good Standing", "bg-success text-white")]
        public void GetStockStatus_ReturnsExpectedStatus(int units, StockStatusLevel expectedLevel, string expectedLabel, string expectedBadge)
        {
            var status = BloodStockHelper.GetStockStatus(units);

            Assert.Equal(expectedLevel, status.Level);
            Assert.Equal(expectedLabel, status.Label);
            Assert.Equal(expectedBadge, status.BadgeClass);
        }

        [Fact]
        public void GetRelativeTime_RecentDateTime_ReturnsJustNow()
        {
            var dt = DateTime.UtcNow.AddSeconds(-10);
            var result = BloodStockHelper.GetRelativeTime(dt);

            Assert.Equal("Updated just now", result);
        }

        [Fact]
        public void GetRelativeTime_MinutesAgo_ReturnsMinutesAgo()
        {
            var dt = DateTime.UtcNow.AddMinutes(-5);
            var result = BloodStockHelper.GetRelativeTime(dt);

            Assert.Equal("Updated 5 min ago", result);
        }

        [Fact]
        public void GetRelativeTime_HoursAgo_ReturnsHoursAgo()
        {
            var dt = DateTime.UtcNow.AddHours(-2);
            var result = BloodStockHelper.GetRelativeTime(dt);

            Assert.Equal("Updated 2 hours ago", result);
        }

        [Fact]
        public void GetRelativeTime_DaysAgo_ReturnsDaysAgo()
        {
            var dt = DateTime.UtcNow.AddDays(-3);
            var result = BloodStockHelper.GetRelativeTime(dt);

            Assert.Equal("Updated 3 days ago", result);
        }
    }
}
