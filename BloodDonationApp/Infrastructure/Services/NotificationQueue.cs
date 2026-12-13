using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Application.Interfaces;

namespace BloodDonationApp.Infrastructure.Services
{
    public class NotificationQueue : INotificationQueue
    {
        private readonly Channel<BloodRequestNotificationJob> _channel;

        public NotificationQueue()
        {
            var options = new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            };
            _channel = Channel.CreateUnbounded<BloodRequestNotificationJob>(options);
        }

        public async ValueTask QueueNotificationAsync(BloodRequestNotificationJob job, CancellationToken cancellationToken = default)
        {
            await _channel.Writer.WriteAsync(job, cancellationToken);
        }

        public IAsyncEnumerable<BloodRequestNotificationJob> ReadAllAsync(CancellationToken cancellationToken = default)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }
}
