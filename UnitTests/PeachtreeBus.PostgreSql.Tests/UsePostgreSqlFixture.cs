using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.Management;

namespace PeachtreeBus.PostgreSql.Tests;

[TestClass]
public class UsePostgreSqlFixture
{
    [TestMethod]
    public void When_Register_Then_RequiredTypesRegistered()
    {
        var usePostgres = new UsePostgreSql();
        Mock<IRegistrationProvider> provider = new();
        usePostgres.Register(provider.Object);

        provider.Verify(x => x.RegisterScoped<IBusDataAccess, PostgreSqlBusDataAccess>(), Times.Once());
        provider.Verify(x => x.RegisterSingleton<IDbConnectionFactory, PostgreSqlConnectionFactory>(), Times.Once());
        provider.Verify(x => x.RegisterSingleton<IDapperTypesHandler, PostgreSqlDapperTypesHandler>(), Times.Once());
        provider.Verify(x => x.RegisterScoped<IManagementDataAccess, PostgreSqlManagementDataAccess>(), Times.Once());
    }
}