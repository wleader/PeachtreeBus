using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Testing;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class SubscriptionDataFixture
{
    private SubscriptionData _data = null!;
    private readonly MockBusConfiguration _config = new();

    private static readonly SubscriberId Subscriber1 = SubscriberId.New();
    private static readonly SubscriberId Subscriber2 = SubscriberId.New();
    private static readonly Subscription Subscription11 = new(Subscriber1, TestData.DefaultTopic);
    private static readonly Subscription Subscription12 = new(Subscriber1, TestData.DefaultTopic2);
    private static readonly Subscription Subscription21 = new(Subscriber2, TestData.DefaultTopic);

    [TestInitialize]
    public void Initialize()
    {
        _config.Reset();
        _data = new(_config.Object);
    }

    private void Then_SubscriberIdsIs(params SubscriberId[] expected)
    {
        Assert.IsNotNull(_data.CurrentSubscriberIds);
        CollectionAssert.AreEqual(expected, _data.CurrentSubscriberIds.ToList());
    }

    private void Then_SubscriptionsIs(params Subscription[] expected)
    {
        Assert.IsNotNull(_data.CurrentSubscriptions);
        CollectionAssert.AreEqual(expected, _data.CurrentSubscriptions.ToList());
    }

    private void Given_Configuration(SubscriptionConfiguration? configuration)
    {
        _config.Given_SubscriptionConfiguration(configuration);
        var subscriptions = configuration?.Subscriptions ?? [];
        Then_SubscriptionsIs(subscriptions.ToArray());
        Then_SubscriberIdsIs(subscriptions.Select(x => x.SubscriberId).Distinct().ToArray());
    }

    private void Given_Configuration(params Subscription[] configuration)
    {
        Given_Configuration(new SubscriptionConfiguration{ Subscriptions = configuration.Distinct().ToList()});
    }
    
    private void Given_NullConfiguration() => Given_Configuration((SubscriptionConfiguration?)null);

    [TestMethod]
    public void Given_SubscriptionConfiguration_When_Get_Then_CurrentAreConfigured()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        Then_SubscriberIdsIs(Subscriber1, Subscriber2);
        Then_SubscriptionsIs(Subscription11, Subscription12, Subscription21);
    }

    [TestMethod]
    public void Given_NullConfiguration_Then_CurrentAreEmpty()
    {
        Given_NullConfiguration();
        Then_SubscriptionsIs();
        Then_SubscriberIdsIs();
    }

    [TestMethod]
    public void Given_Configuration_When_RemoveSingleSubscriber_Then_CurrentAreUpdated()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        _data.Remove(Subscription21);
        Then_SubscriptionsIs(Subscription11, Subscription12);
        Then_SubscriberIdsIs(Subscriber1);
    }
    
    [TestMethod]
    public void Given_Configuration_When_RemoveMultipleSubscriber_Then_CurrentAreUpdated()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        _data.Remove(Subscription11);
        Then_SubscriptionsIs(Subscription12, Subscription21);
        Then_SubscriberIdsIs(Subscriber1, Subscriber2);
    }

    [TestMethod]
    public void Given_NullConfiguration_When_RemoveNotFound_Then_NoError()
    {
        Given_NullConfiguration();
        _data.Remove(new Subscription(SubscriberId.New(), TestData.DefaultTopic));
        Then_SubscriberIdsIs();
        Then_SubscriptionsIs();
    }

    [TestMethod]
    public void Given_Configuration_When_RemoveNotFound_Then_NoError_And_CurrentAreNotUpdated()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        _data.Remove(new Subscription(SubscriberId.New(), TestData.DefaultTopic));
        Then_SubscriberIdsIs(Subscriber1, Subscriber2);
        Then_SubscriptionsIs(Subscription11, Subscription12, Subscription21);
    }

    [TestMethod]
    public void Given_NullConfiguration_When_Add_Then_CurrentAreUpdated()
    {
        Given_NullConfiguration();
        var newSub = new Subscription(SubscriberId.New(), TestData.DefaultTopic);
        _data.Add(newSub);
        Then_SubscriberIdsIs(newSub.SubscriberId);
        Then_SubscriptionsIs(newSub);
    }

    [TestMethod]
    public void
        Given_Configuration_When_Add_Then_CurrentAreUpdated()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        var newSub = new Subscription(SubscriberId.New(), TestData.DefaultTopic);
        _data.Add(newSub);
        Then_SubscriberIdsIs(Subscriber1, Subscriber2, newSub.SubscriberId);
        Then_SubscriptionsIs(Subscription11, Subscription12, Subscription21, newSub);
    }

    [TestMethod]
    public void Given_Configuration_When_AddDuplicate_Then_NoError()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        _data.Add(Subscription21);
        Then_SubscriberIdsIs(Subscriber1, Subscriber2);
        Then_SubscriptionsIs(Subscription11, Subscription12, Subscription21);
    }
    
    [TestMethod]
    public void Given_Configuration_When_AddNewTopicForExistingSubscriber_Then_SubscriberIdsNotUpdated()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        _data.Add(new(Subscriber1, new("NewTopic")));
        Then_SubscriberIdsIs(Subscriber1, Subscriber2);
    }

    [TestMethod]
    public void Given_ConfigurationWithDuplicates_Then_CurrentIsDistinct()
    {
        Given_Configuration(Subscription11, Subscription11);
        Then_SubscriberIdsIs(Subscriber1);
        Then_SubscriptionsIs(Subscription11);
    }

    [TestMethod]
    public void Given_Configuration_When_Add_Then_ConfigurationIsUnchanged()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        var original = _config.Object.SubscriptionConfiguration!.Subscriptions.ToArray();
        _data = new(_config.Object);
        _data.Add(new(SubscriberId.New(), TestData.DefaultTopic));
        CollectionAssert.AreEqual(original, _config.Object.SubscriptionConfiguration!.Subscriptions);
    }
    
    [TestMethod]
    public void Given_Configuration_When_Remove_Then_ConfigurationIsUnchanged()
    {
        Given_Configuration(Subscription11, Subscription12, Subscription21);
        var original = _config.Object.SubscriptionConfiguration!.Subscriptions.ToArray();
        _data = new(_config.Object);
        _data.Remove(Subscription11);
        CollectionAssert.AreEqual(original, _config.Object.SubscriptionConfiguration!.Subscriptions);
    }
}