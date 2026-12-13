using System.Collections.Generic;
using System.Linq;

namespace PeachtreeBus.Subscriptions;

public interface ISubscriberIdsProvider
{
    IReadOnlyList<SubscriberId> Get();
}

public class SubscriberIdsProvider(
    IBusConfiguration busConfiguration)
    : ISubscriberIdsProvider
{
    public IReadOnlyList<SubscriberId> Get() =>
    [
        .. (busConfiguration.SubscriptionConfiguration?.Subscriptions ?? [])
        .Select(x => x.SubscriberId)
        .Distinct()
    ];
}