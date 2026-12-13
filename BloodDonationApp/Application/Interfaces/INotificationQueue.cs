using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BloodDonationApp.Application.Common;

namespace BloodDonationApp.Application.Interfaces
{
    public interface INotificationQueue
    {
        ValueTask QueueNotificationAsync(BloodRequestNotificationJob job, CancellationToken cancellationToken = default);
        IAsyncEnumerable<BloodRequestNotificationJob> ReadAllAsync(CancellationToken cancellationToken = default);
    }
}
