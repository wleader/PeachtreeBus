using System.Collections.Generic;
using System.Threading.Tasks;

namespace PeachtreeBus.Subscriptions;

public interface ISubscriptionManager
{
    Task AddSubscription(Subscription subscription);
    Task RemoveSubscription(Subscription subscription);
    Task Refresh(Subscription subscription);
    IReadOnlyList<Subscription> CurrentSubscriptions { get; }
}
