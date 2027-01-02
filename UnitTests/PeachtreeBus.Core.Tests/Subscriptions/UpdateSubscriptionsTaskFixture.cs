using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Subscriptions;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class UpdateSubscriptionsTaskFixture
{
    private UpdateSubscriptionsTask _task = null!;
    private readonly Mock<ISubscriptionManager> _manager = new();

    [TestInitialize]
    public void Initialize()
    {
        _manager.Reset();

        _task = new(_manager.Object);
    }

    [TestMethod]
    public async Task Given_NoConfiguration_When_DoWork_Then_False()
    {
        _manager.SetupGet(x => x.CurrentSubscriptions).Returns([]);
        Assert.IsFalse(await _task.RunOne());
    }

    [TestMethod]
    public async Task Given_Configuration_When_DoWork_Then_Subscribes_And_WorkDone()
    {
        List<Subscription> subs =
        [
            new (SubscriberId.New(), new("Topic1")),
            new (SubscriberId.New(), new("Topic2")),
        ];
        _manager.SetupGet(x => x.CurrentSubscriptions)
            .Returns(subs);

        Assert.IsTrue(await _task.RunOne());
        foreach (var sub in subs)
        {
            _manager.Verify(x => x.Refresh(sub), Times.Once);
        }

        // once it is complete, a second run returns false
        Assert.IsFalse(await _task.RunOne());
    }
}
