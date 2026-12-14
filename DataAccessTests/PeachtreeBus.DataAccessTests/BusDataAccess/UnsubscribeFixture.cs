using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Testing;

namespace PeachtreeBus.DataAccessTests.BusDataAccess;

public abstract class UnsubscribeFixture : BusDataAccessFixtureBase
{
    [TestInitialize]
    public override Task Initialize() => base.Initialize();
    
    [TestCleanup]
    public override Task Cleanup() => base.Cleanup();

    private async Task<Subscription> Given_Subscription(SubscriberId? subscriberId = null,
        Topic? topic = null)
    {
        var result = new Subscription(
            subscriberId ?? SubscriberId.New(),
            topic ?? new Topic("topic"));
        await BusDataAccess.Subscribe(result.SubscriberId, result.Topic, DateTime.UtcNow.AddHours(1));
        return result;
    }

    [TestMethod]
    public async Task Given_SubscriptionIsLocked_When_Unsubscribe_Then_Blocks()
    {
        var sub = await Given_Subscription();
        var rowlock = TestDataAccess.LockRows<SubscriptionsRow>(TestConfig.Subscriptions, 1); 
        var t = BusDataAccess.Unsubscribe(sub.SubscriberId, sub.Topic);
        await t.AssertIsBlocked();
        rowlock.Dispose();
        await t;
    }



    [TestMethod]
    public async Task Given_Subscription_When_Unsubscribe_Then_RowIsDeleted()
    {
        var sub = await Given_Subscription();
        //await Task.Delay(10, TestContext.CancellationToken);
        await BusDataAccess.Unsubscribe(sub.SubscriberId, sub.Topic);
        //await Task.Delay(10, TestContext.CancellationToken);
        var rows = await TestDataAccess.GetTableContent<SubscriptionsRow>(TestConfig.Subscriptions);
        Assert.IsEmpty(rows);
    }
    
    [TestMethod]
    public async Task Given_NonMatchingRows_When_Unsubscribe_Then_NotMatchingRowsAreNotDeleted()
    {
        var nonMatchingSub = await Given_Subscription();
        var matchingSub = await Given_Subscription();
        //await Task.Delay(10, TestContext.CancellationToken);
        await BusDataAccess.Unsubscribe(matchingSub.SubscriberId, matchingSub.Topic);
        //await Task.Delay(10, TestContext.CancellationToken);
        var rows = await TestDataAccess.GetTableContent<SubscriptionsRow>(TestConfig.Subscriptions);
        Assert.HasCount(1, rows);
        Assert.AreEqual(nonMatchingSub.SubscriberId, rows[0].SubscriberId);
    }
    
    [TestMethod]
    public async Task Given_MatchingRow_When_Unsubscribe_Then_RowIsDeleted()
    {
        var nonMatchingSub = await Given_Subscription();
        var matchingSub = await Given_Subscription();
        //await Task.Delay(10);
        await BusDataAccess.Unsubscribe(matchingSub.SubscriberId, matchingSub.Topic);
        //await Task.Delay(10);
        var rows = await TestDataAccess.GetTableContent<SubscriptionsRow>(TestConfig.Subscriptions);
        Assert.DoesNotContain(x => x.SubscriberId == matchingSub.SubscriberId, rows);
    }

    // This is populated automatically by the test runner.
    // ReSharper disable once MemberCanBePrivate.Global
    [ExcludeFromCodeCoverage]
    public TestContext TestContext { get; set; } = null!;
}