using System.Collections.Generic;
using System.Linq;
using Moq;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Testing.Subscriptions;

public class MockSubscriptionData
{
    // ReSharper disable once MemberCanBePrivate.Global
    public Mock<ISubscriptionData> Mock { get; } = new();
    public ISubscriptionData Object => Mock.Object;
    public IReadOnlyList<SubscriberId> CurrentSubscriberIds { get; private set; } = [];
    public IReadOnlyList<Subscription> CurrentSubscriptions { get; private set; } = [];

    public MockSubscriptionData() => Reset();

    public void Reset()
    {
        Mock.Reset();
        CurrentSubscriberIds = [];
        CurrentSubscriptions = [];
        Mock.SetupGet(x => x.CurrentSubscriberIds)
            .Returns(() => CurrentSubscriberIds);
        Mock.SetupGet(x => x.CurrentSubscriptions)
            .Returns(() => CurrentSubscriptions);
    }

    public void Given_CurrentSubscriberIds(IEnumerable<SubscriberId> ids) => CurrentSubscriberIds = ids.ToList();

    public void Given_CurrentSubscriptions(IEnumerable<Subscription> subscriptions) => CurrentSubscriptions = subscriptions.ToList();
}