using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.DatabaseTesting.EfCore;

[TestClass]
public class AuditLogFixture
{
    [TestMethod]
    public void Then_AuditLogHasProperties()
    {
        var now = DateTime.UtcNow;
        var a = new AuditLog
        {
            Id = 10,
            Message = "Hello World.",
            Occurred = now,
        };
        Assert.AreEqual(10, a.Id);
        Assert.AreEqual("Hello World.", a.Message);
        Assert.AreEqual(now, a.Occurred);
    }
}
