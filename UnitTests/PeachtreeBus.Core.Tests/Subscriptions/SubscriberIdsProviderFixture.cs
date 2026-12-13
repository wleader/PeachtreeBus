using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Testing;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class SubscriberIdsProviderFixture
{
    private SubscriberIdsProvider _provider = null!;
    private readonly MockBusConfiguration _config = new();
    
    [TestInitialize]
    public void Initialize()
    {
        
        _provider = new(_config.Object);
    }
    
    [TestMethod]
    public void Given_NoSubscriptionConfiguration_When_Get_Then_ResultIsEmpty()
    {
        _config.Given_SubscriptionConfiguration(null);
        var actual = _provider.Get();
        Assert.IsNotNull(actual);
        Assert.IsEmpty(actual);
    }

    [TestMethod]
    public void Given_Subscriptions_When_Get_Then_ResultIsDistinct()
    {
        var sub1 = SubscriberId.New();
        var sub2 = SubscriberId.New();

        _config.Given_SubscriptionConfiguration(new()
        {
            Subscriptions =
            [
                new(sub1, TestData.DefaultTopic),
                new(sub2, TestData.DefaultTopic),
                new(sub1, TestData.DefaultTopic2),
                new(sub2, TestData.DefaultTopic2),
            ],
        });

        var actual = _provider.Get();
        List<SubscriberId> expected = [sub1, sub2];
        CollectionAssert.AreEqual(expected, actual.ToArray());
    }
}