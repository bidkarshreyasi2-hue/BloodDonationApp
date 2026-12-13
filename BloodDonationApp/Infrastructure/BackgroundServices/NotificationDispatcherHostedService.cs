using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Hubs;
using BloodDonationApp.Services;
using Serilog;

namespace BloodDonationApp.Infrastructure.BackgroundServices
{
    public class NotificationDispatcherHostedService : BackgroundService
    {
        private readonly INotificationQueue _notificationQueue;
        private readonly IServiceProvider _serviceProvider;

        public NotificationDispatcherHostedService(
            INotificationQueue notificationQueue,
            IServiceProvider serviceProvider)
        {
            _notificationQueue = notificationQueue;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Log.Information("NotificationDispatcherHostedService background worker started.");

            await foreach (var job in _notificationQueue.ReadAllAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                await ProcessJobWithRetryAsync(job, stoppingToken);
            }

            Log.Information("NotificationDispatcherHostedService background worker stopped.");
        }

        private async Task ProcessJobWithRetryAsync(BloodRequestNotificationJob job, CancellationToken stoppingToken)
        {
            const int maxRetries = 3;
            int attempt = 0;

            while (attempt < maxRetries && !stoppingToken.IsCancellationRequested)
            {
                attempt++;
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var bloodRequestRepository = scope.ServiceProvider.GetRequiredService<IBloodRequestRepository>();
                    var recommendationService = scope.ServiceProvider.GetRequiredService<IDonorRecommendationService>();
                    var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

                    var bloodRequest = await bloodRequestRepository.GetByIdAsync(job.BloodRequestId);
                    if (bloodRequest == null)
                    {
                        Log.Warning("BloodRequest #{RequestId} not found during notification dispatch.", job.BloodRequestId);
                        return;
                    }

                    // 1. Dispatch in-app notifications to top matching donors
                    await recommendationService.NotifyTopDonorsAsync(bloodRequest);

                    // 2. Broadcast real-time match alert to connected matching donors via SignalR
                    string bloodGroup = $"BloodType_{bloodRequest.BloodType.Trim().ToUpper().Replace(" ", "+")}";
                    await hubContext.Clients.Group(bloodGroup).SendAsync("ReceiveMatchAlert", new
                    {
                        id = bloodRequest.Id,
                        patientName = bloodRequest.PatientName,
                        bloodType = bloodRequest.BloodType,
                        units = bloodRequest.Units,
                        hospital = bloodRequest.Hospital,
                        city = bloodRequest.City,
                        urgencyLevel = bloodRequest.UrgencyLevel.ToString(),
                        status = bloodRequest.Status.ToString(),
                        createdAt = bloodRequest.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                    }, stoppingToken);

                    Log.Information("Successfully dispatched notifications for BloodRequest #{RequestId} on attempt {Attempt}.", job.BloodRequestId, attempt);
                    return; // Processed successfully
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Failed attempt {Attempt} of {MaxRetries} dispatching notifications for BloodRequest #{RequestId}.", attempt, maxRetries, job.BloodRequestId);

                    if (attempt >= maxRetries)
                    {
                        Log.Error(ex, "Exhausted all {MaxRetries} retry attempts dispatching notifications for BloodRequest #{RequestId}.", maxRetries, job.BloodRequestId);
                    }
                    else
                    {
                        try
                        {
                            await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), stoppingToken);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                    }
                }
            }
        }
    }
}
