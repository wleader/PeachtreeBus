using Microsoft.Extensions.Configuration;
using Moq;
using PeachtreeBus.DatabaseTesting.PostgreSql;

namespace PeachtreeBus.DatabaseTesting.Fixtures;

[TestClass]
public class PostgreSqlTestSettingFixture
{
    private readonly Mock<IConfigurationRoot> _configRoot = new();
    
    [TestMethod]
    public void Then_DatabaseTypeIsMsSql()
    {
        var settings = new PostgreSqlTestSettings(_configRoot.Object);
        Assert.AreEqual("PostgreSQL", settings.DatabaseType);
    }
}