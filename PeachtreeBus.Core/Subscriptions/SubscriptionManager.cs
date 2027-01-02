using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PeachtreeBus.Data;

namespace PeachtreeBus.Subscriptions;

public class SubscriptionManager(
    ISubscriptionData subscriptionData,
    IBusDataAccess dataAccess,
    IBusConfiguration config,
    ISystemClock clock) : ISubscriptionManager
{
    private static readonly TimeSpan DefaultLifespan = TimeSpan.FromHours(1);

    public async Task AddSubscription(Subscription subscription)
    {
        subscriptionData.Add(subscription);
        await Refresh(subscription);
    }

    public async Task RemoveSubscription(Subscription subscription)
    {
        subscriptionData.Remove(subscription);
        await dataAccess.Unsubscribe(subscription.SubscriberId, subscription.Topic);
    }

    public async Task Refresh(Subscription subscription)
    {
        var lifespan = config.SubscriptionConfiguration?.Lifespan ?? DefaultLifespan;
        var until = clock.UtcNow.Add(lifespan);
        await dataAccess.Subscribe(subscription.SubscriberId, subscription.Topic, until);
    }

    public IReadOnlyList<Subscription> CurrentSubscriptions => subscriptionData.CurrentSubscriptions;
}