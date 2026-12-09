using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.Management;

namespace PeachtreeBus.MsSql.Tests;

[TestClass]
public class UseMsSqlFixture
{
    [TestMethod]
    public void When_Register_Then_RequiredTypesRegistered()
    {
        var useMsSql = new UseMsSql();
        Mock<IRegistrationProvider> provider = new();
        useMsSql.Register(provider.Object);

        provider.Verify(x => x.RegisterScoped<IBusDataAccess, MsSqlBusDataAccess>(), Times.Once());
        provider.Verify(x => x.RegisterSingleton<IDbConnectionFactory, MsSqlConnectionFactory>(), Times.Once());
        provider.Verify(x => x.RegisterSingleton<IDapperTypesHandler, MsSqlDapperTypesHandler>(), Times.Once());
        provider.Verify(x => x.RegisterScoped<IManagementDataAccess, MsSqlManagementDataAccess>(), Times.Once());
    }
}