using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;
using System;
using System.Collections.Generic;

namespace PeachtreeBus.Abstractions.Tests;

[TestClass]
public class SubscriptionConfigurationFixture : BaseConfigurationFixture<SubscriptionConfiguration>
{
    protected override SubscriptionConfiguration CreateConfiguration(bool useDefaults) =>
        new()
        {
            Subscriptions = [],
            UseDefaultFailedHandler = useDefaults,
            UseDefaultRetryStrategy = useDefaults,
        };

    [TestMethod]
    public void Then_SubscriptionsAreInit()
    {
        List<Subscription> expected = [];
        CollectionAssert.AreEqual(expected, _config.Subscriptions);
    }

    [TestMethod]
    public void Then_LifespanIsReadWrite()
    {
        var timespan = TimeSpan.FromSeconds(12);
        _config.Lifespan = timespan;
        Assert.AreEqual(timespan, _config.Lifespan);
    }
}
