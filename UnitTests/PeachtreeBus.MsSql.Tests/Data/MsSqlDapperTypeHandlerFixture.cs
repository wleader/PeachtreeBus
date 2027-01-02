using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Core.Tests.Data;
using PeachtreeBus.Data;

namespace PeachtreeBus.MsSql.Tests.Data;

[TestClass]
public class MsSqlDapperTypeHandlerFixture : DapperTypeMappersFixture<MsSqlDapperTypesHandler>
{
    [TestInitialize]
    public override void Initialize()
    {
        base.Initialize();
    }

    protected override MsSqlDapperTypesHandler CreateHandler() => new(SqlMapper.Object, Serializer.Object);
    
    [TestMethod]
    public void When_Configure_Then_MsSqlTypeHandlersRegistered()
    {
        _handler.Configure();
        Then_TypeHandlerRegistered<UtcDateTime, MsSqlUtcDateTimeHandler>();
    }
}