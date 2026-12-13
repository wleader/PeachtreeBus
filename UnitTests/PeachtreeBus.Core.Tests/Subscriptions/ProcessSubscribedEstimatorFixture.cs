using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Core.Tests.Tasks;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class ProcessSubscribedEstimatorFixture : ProcessEstimatorFixtureBase<ProcessSubscribedEstimator>
{
    private readonly Mock<ISubscriberIdsProvider> _idsProvider = new();
    private List<SubscriberId> _ids = [];
    
    [TestInitialize]
    public void Initialize()
    {
        _dataAccess.Reset();
        _idsProvider.Reset();
        _idsProvider.Setup(x => x.Get())
            .Returns(() => _ids);
        _estimator = new(_dataAccess.Object, _idsProvider.Object);
    }

    protected override void Given_Configuration() => _ids = [TestData.DefaultSubscriberId];
    protected override void Given_NoConfiguration() => _ids = [];
    protected override void Given_DataAccessResult(long value) =>
        _dataAccess.Setup(x => x.EstimateSubscribedPending(It.IsAny<IEnumerable<SubscriberId>>()))
            .ReturnsAsync(value);
    protected override void Given_DataAccessThrows<T>(T exception) =>
        _dataAccess.Setup(x => x.EstimateSubscribedPending(It.IsAny<IEnumerable<SubscriberId>>())).ThrowsAsync(exception);

    protected override void VerifyDataAccessArguments() =>
        _dataAccess.Verify(d => d.EstimateSubscribedPending(
            It.Is<IEnumerable<SubscriberId>>(s => 
                s.SequenceEqual(_ids))),
            Times.Once);
}
