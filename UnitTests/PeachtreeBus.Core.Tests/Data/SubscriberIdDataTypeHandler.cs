using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Data;
using PeachtreeBus.Subscriptions;
using System.Data;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class SubscriberIdDataTypeHandler : TypeHandlerFixtureBase<SubscriberId, SubscriberIdHandler>
{
    [TestMethod]
    [DataRow("subscriber")]
    public void Given_Value_When_SetValue_Then_ParameterIsSetup(string value)
    {
        VerifySetValue(new SubscriberId(value), DbType.String, value);
    }

    [TestMethod]
    [DataRow("subscriber")]
    [DataRow("")]
    public void Given_Value_When_Parse_Then_Result(string value)
    {
        Assert.AreEqual(value, _handler.Parse(value).Value);
    }
}