using System;
using System.Threading;
using System.Threading.Tasks;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Data;
using BloodDonationApp.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace BloodDonationApp.Infrastructure.BackgroundServices
{
    /// <summary>Every 10 minutes moves blood bags past their expiry date to Expired and writes a ledger row for each.</summary>
    public class ExpiryHostedService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
        private readonly IServiceProvider _serviceProvider;

        public ExpiryHostedService(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Log.Information("ExpiryHostedService started (checks every {Minutes} minutes).", Interval.TotalMinutes);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); // let the database finish seeding
                while (!stoppingToken.IsCancellationRequested)
                {
                    await RunOnceAsync();
                    await Task.Delay(Interval, stoppingToken);
                }
            }
            catch (OperationCanceledException) { /* app is shutting down */ }
        }

        private async Task RunOnceAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var count = await BloodUnitRules.ExpireOldAsync(db, "Auto-expired by background job (35-day limit)");
                if (count > 0)
                {
                    scope.ServiceProvider.GetRequiredService<IBloodInventoryService>().ClearInventoryCache();
                    Log.Information("ExpiryHostedService expired {Count} blood bag(s).", count);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "ExpiryHostedService run failed.");
            }
        }
    }
}
