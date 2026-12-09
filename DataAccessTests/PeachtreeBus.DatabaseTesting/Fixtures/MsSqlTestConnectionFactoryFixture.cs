using Microsoft.Data.SqlClient;
using Moq;
using PeachtreeBus.DatabaseTesting.MsSql;

namespace PeachtreeBus.DatabaseTesting.Fixtures;

[TestClass]
public class MsSqlTestConnectionFactoryFixture
{
    private readonly Mock<ITestSettings> _settings = new();
    private MsSqlTestConnectionFactory _factory = null!;
    
    private const string ServerConnectionString = "Server=(local);Database=";
    private const string DatabaseConnectionString = "Server=(local);Database=PeachtreeBus";
    
    [TestInitialize]
    public void Initialize()
    {
        _settings.Reset();
        
        _settings.SetupGet(x => x.ConnectionString)
            .Returns(DatabaseConnectionString);
        _settings.SetupGet(x => x.ServerConnectionString)
            .Returns(ServerConnectionString);
        
        _factory = new(_settings.Object);
    }

    [TestMethod]
    public void When_GetServerConnection_Then_ServerConnectionStringIsUsed()
    {
        var c =  _factory.GetServerConnection() as SqlConnection;
        Assert.IsNotNull(c);
        Assert.AreEqual(ServerConnectionString, c.ConnectionString);
    }
    
    [TestMethod]
    public void When_GetDatabaseConnection_Then_ServerConnectionStringIsUsed()
    {
        var c =  _factory.GetDatabaseConnection() as SqlConnection;
        Assert.IsNotNull(c);
        Assert.AreEqual(DatabaseConnectionString, c.ConnectionString);
    }
}