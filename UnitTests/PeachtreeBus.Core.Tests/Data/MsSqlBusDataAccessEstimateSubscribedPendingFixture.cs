using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading.Tasks;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class MsSqlBusDataAccessEstimateSubscribedPendingFixture : MsSqlBusDataAccessFixtureBase
{
    [TestMethod]
    public async Task Given_SubscriberId_When_EstimateSubscribedPending_Then_TableNameIsSet()
    {
        await _dataAccess.EstimateSubscribedPending([TestData.DefaultSubscriberId]);
        AssertStatementContains("FROM [PBus].[Subscribed_Pending]");
    }

    [TestMethod]
    public async Task Given_SubscriberId_When_EstimateSubscribedPending_Then_ParametersAreSet()
    {
        List<SubscriberId> ids = [TestData.DefaultSubscriberId];
        await _dataAccess.EstimateSubscribedPending(ids);
        AssertEnumerableParameterSet("@Subscribers", ids.Select(x => x.Value));
    }
}
