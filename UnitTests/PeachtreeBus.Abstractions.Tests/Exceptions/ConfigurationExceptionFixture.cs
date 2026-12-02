using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Exceptions;

namespace PeachtreeBus.Abstractions.Tests.Exceptions;

[TestClass]
public class ConfigurationExceptionFixture
{
    [TestMethod]
    public void When_New_Then_Message()
    {
        const string message = "Test Message.";
        var ex = new ConfigurationException(message);
        Assert.AreEqual(message, ex.Message);
    }
}