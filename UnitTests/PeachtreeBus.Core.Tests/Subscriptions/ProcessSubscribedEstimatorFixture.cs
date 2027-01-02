using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Core.Tests.Tasks;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Testing.Subscriptions;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class ProcessSubscribedEstimatorFixture : ProcessEstimatorFixtureBase<ProcessSubscribedEstimator>
{
    private readonly MockSubscriptionData _subscriptionData = new();
    
    [TestInitialize]
    public void Initialize()
    {
        _dataAccess.Reset();
        _subscriptionData.Reset();
        _estimator = new(_dataAccess.Object, _subscriptionData.Object);
    }

    protected override void Given_Configuration() => _subscriptionData.Given_CurrentSubscriberIds([TestData.DefaultSubscriberId]);
    protected override void Given_NoConfiguration() =>  _subscriptionData.Given_CurrentSubscriberIds([]);
    protected override void Given_DataAccessResult(long value) =>
        _dataAccess.Setup(x => x.EstimateSubscribedPending(It.IsAny<IEnumerable<SubscriberId>>()))
            .ReturnsAsync(value);
    protected override void Given_DataAccessThrows<T>(T exception) =>
        _dataAccess.Setup(x => x.EstimateSubscribedPending(It.IsAny<IEnumerable<SubscriberId>>())).ThrowsAsync(exception);

    protected override void VerifyDataAccessArguments() =>
        _dataAccess.Verify(d => d.EstimateSubscribedPending(
            _subscriptionData.CurrentSubscriberIds),
            Times.Once);
}
