using Microsoft.Extensions.Configuration;
using Moq;
using PeachtreeBus.DatabaseTesting.MsSql;

namespace PeachtreeBus.DatabaseTesting.Fixtures;

[TestClass]
public class MsSqlTestSettingFixture
{
    private readonly Mock<IConfigurationRoot> _configRoot = new();
    
    [TestMethod]
    public void Then_DatabaseTypeIsMsSql()
    {
        var settings = new MsSqlTestSettings(_configRoot.Object);
        Assert.AreEqual("MicrosoftSQL", settings.DatabaseType);
    }
}