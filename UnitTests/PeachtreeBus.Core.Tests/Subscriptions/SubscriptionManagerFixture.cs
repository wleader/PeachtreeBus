using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.Subscriptions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PeachtreeBus.Testing;
using PeachtreeBus.Testing.Subscriptions;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class SubscriptionManagerFixture
{
    private SubscriptionManager _manager = null!;
    private readonly MockSubscriptionData _subscriptionData = new();
    private readonly Mock<IBusDataAccess> _dataAccess = new();
    private readonly MockBusConfiguration _configuration = new();
    private readonly MockSystemClock _clock = new();
    
    private static readonly Subscription Subscription = new(TestData.DefaultSubscriberId, TestData.DefaultTopic);

    [TestInitialize]
    public void Initialize()
    {
        _subscriptionData.Reset();
        _dataAccess.Reset();
        _configuration.Reset();
        _clock.Reset();
        
        _subscriptionData.Given_CurrentSubscriptions([Subscription]);

        _manager = new(
            _subscriptionData.Object,
            _dataAccess.Object,
            _configuration.Object,
            _clock.Object);
    }

    [TestMethod]
    public async Task When_AddSubscription_Then_AddedToData_And_Subscribed()
    {
        var configuration = new SubscriptionConfiguration
        {
            Lifespan = TimeSpan.FromMinutes(30),
            Subscriptions = []
        };
        _configuration.Given_SubscriptionConfiguration(configuration);

        await _manager.AddSubscription(Subscription);

        _subscriptionData.Mock.Verify(x => x.Add(Subscription), Times.Once);
        _dataAccess.Verify(x => x.Subscribe(
            Subscription.SubscriberId,
            Subscription.Topic,
            _clock.UtcNow.Add(configuration.Lifespan)),
            Times.Once);
    }

    [TestMethod]
    public async Task When_RemoveSubscription_Then_RemovedFromData_And_Subscribed()
    {
        await _manager.RemoveSubscription(Subscription);

        _subscriptionData.Mock.Verify(x => x.Remove(Subscription), Times.Once);
        _dataAccess.Verify(x => x.Unsubscribe(
            Subscription.SubscriberId,
            Subscription.Topic), Times.Once);
    }

    [TestMethod]
    public async Task Given_ConfiguredLifespan_When_Refresh_UsesConfiguredLifespan()
    {
        var configuration = new SubscriptionConfiguration
        {
            Lifespan = TimeSpan.FromMinutes(45),
            Subscriptions = []
        };
        _configuration.Given_SubscriptionConfiguration(configuration);

        await _manager.Refresh(Subscription);

        _dataAccess.Verify(x => x.Subscribe(
            Subscription.SubscriberId,
            Subscription.Topic,
            _clock.UtcNow.Add(configuration.Lifespan)),
            Times.Once);
    }

    [TestMethod]
    public async Task Given_NullConfiguration_When_Refresh_Then_LifespanIsDefault()
    {
        _configuration.Given_SubscriptionConfiguration(null);
        await _manager.Refresh(Subscription);

        _dataAccess.Verify(x => x.Subscribe(
            Subscription.SubscriberId,
            Subscription.Topic,
            _clock.UtcNow.AddHours(1)),
            Times.Once);
    }

    [TestMethod]
    public void When_GetCurrentSubscriptions_Then_ResultIsFromSubscriptionData()
    {
        IReadOnlyList<Subscription> expected = new List<Subscription>();
        _subscriptionData.Mock.SetupGet(x => x.CurrentSubscriptions).Returns(expected);
        Assert.AreSame(expected, _manager.CurrentSubscriptions);
    }
}
