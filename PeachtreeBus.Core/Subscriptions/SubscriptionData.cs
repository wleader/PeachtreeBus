using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace PeachtreeBus.Subscriptions;

/// <summary>
/// Defines an interface the in-memory subscriptions data. User code should not access
/// this directly, instead user code should utilize ISubscriptionManager.
/// </summary>
public interface ISubscriptionData
{
    IReadOnlyList<SubscriberId> CurrentSubscriberIds { get; }
    IReadOnlyList<Subscription> CurrentSubscriptions { get; }
    void Add(Subscription subscription);
    void Remove(Subscription subscription);
}

public class SubscriptionData(IBusConfiguration configuration) : ISubscriptionData
{
    private readonly Lock _lock = new();
    private List<SubscriberId>? _cachedSubscriberIds;
    private List<Subscription>? _cachedSubscriptions;

    public IReadOnlyList<SubscriberId> CurrentSubscriberIds => GetSubscriberIds();
    public IReadOnlyList<Subscription> CurrentSubscriptions => GetCurrentSubscriptions();
    
    public void Add(Subscription subscription)
    {
        lock (_lock)
        {
            _cachedSubscriptions ??= GetConfiguredSubscriptions();
            if (_cachedSubscriptions.Contains(subscription))
                return;
            _cachedSubscriptions.Add(subscription);
            _cachedSubscriberIds = null;
        }
    }

    public void Remove(Subscription subscription)
    {
        lock (_lock)
        {
            _cachedSubscriptions ??= GetConfiguredSubscriptions();
            _cachedSubscriptions.Remove(subscription);
            _cachedSubscriberIds = null;
        }
    }

    private List<SubscriberId> GetSubscriberIds()
    {
        lock (_lock)
        {
            _cachedSubscriptions ??= GetConfiguredSubscriptions();
            _cachedSubscriberIds ??= _cachedSubscriptions
                .Select(x => x.SubscriberId)
                .Distinct()
                .ToList();
            return _cachedSubscriberIds;
        }
    }

    private List<Subscription> GetCurrentSubscriptions()
    {
        lock (_lock)
        {
            return _cachedSubscriptions ??= GetConfiguredSubscriptions();
        }
    }

    private List<Subscription> GetConfiguredSubscriptions()
    {
        return (configuration.SubscriptionConfiguration?.Subscriptions ?? []).Distinct().ToList();
    }
}