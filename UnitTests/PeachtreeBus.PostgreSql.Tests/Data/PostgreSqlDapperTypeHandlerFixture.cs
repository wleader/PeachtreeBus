using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Core.Tests.Data;
using PeachtreeBus.Data;

namespace PeachtreeBus.PostgreSql.Tests.Data;

[TestClass]
public class PostgreSqlDapperTypeHandlerFixture : DapperTypeMappersFixture<PostgreSqlDapperTypesHandler>
{
    [TestInitialize]
    public override void Initialize()
    {
        base.Initialize();
    }

    protected override PostgreSqlDapperTypesHandler CreateHandler() => new(SqlMapper.Object, Serializer.Object);
    
    [TestMethod]
    public void When_Configure_Then_PostgreSqlTypeHandlersRegistered()
    {
        _handler.Configure();
        Then_TypeHandlerRegistered<UtcDateTime, PostgreSqlUtcDateTimeHandler>();
    }
}