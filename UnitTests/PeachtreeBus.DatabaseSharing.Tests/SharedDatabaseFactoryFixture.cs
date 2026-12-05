using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class SharedDatabaseFactoryFixture
{
    private readonly MockConnectionFactory _connectionFactory = new();
    private Mock<IShareObjectsBetweenScopes> _shareObjects = new();
    private SharedDatabaseFactory _factory = null!;
    private SharedDatabase _existing = null!; 
    
    [TestInitialize]
    public void Initialize()
    {
        _existing = new(_connectionFactory);
        _existing.Reconnect();
        
        _connectionFactory.Reset();
        _factory = new(_connectionFactory, _shareObjects.Object);
    }
    
    [TestMethod]
    public void Given_SharedObjectHasDatabase_When_Get_Then_SharedIsReturned()
    {
        _shareObjects.SetupGet(x => x.SharedDatabase)
            .Returns(() => _existing);
        
        Assert.AreSame(_existing, _factory.GetSharedDatabase());
    }

    [TestMethod]
    public void Given_SharedObjectDoesNotHaveDatabase_When_Get_Then_NewIsReturned_And_SharedObjectsIsSet()
    {
        _shareObjects.SetupGet(x => x.SharedDatabase)
            .Returns(() => null);
        
        var actual = _factory.GetSharedDatabase();
        _shareObjects.VerifySet(x => x.SharedDatabase = actual);
        
        actual.Reconnect();
        Assert.AreSame(_connectionFactory.Connections[0].Object.Connection, actual.DbConnection);
    }
}