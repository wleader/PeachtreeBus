using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading.Tasks;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class MsSqlBusDataAccessGetPendingSubscribedFixture : MsSqlBusDataAccessFixtureBase
{
    [TestMethod]
    public async Task Given_SubscriberId_When_GetPendingSubscribed_Then_TableNameIsSet()
    {
        await _dataAccess.GetPendingSubscribed([TestData.DefaultSubscriberId]);
        AssertStatementContains("FROM [PBus].[Subscribed_Pending]");
    }

    [TestMethod]
    public async Task Given_SubscriberId_When_GetPendingSubscribed_Then_ParametersAreSet()
    {
        List<SubscriberId> ids = [TestData.DefaultSubscriberId];
        await _dataAccess.GetPendingSubscribed(ids);
        AssertEnumerableParameterSet("@Subscribers", ids.Select(x=>x.Value));
    }
}
