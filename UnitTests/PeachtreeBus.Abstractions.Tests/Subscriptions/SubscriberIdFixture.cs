using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Abstractions.Tests.Subscriptions;

[TestClass]
public class SubscriberIdFixture
{
    [TestMethod]
    public void Given_String_When_New_Then_Value()
    {
        const string value = "subscriber";
        var actual = new SubscriberId(value);
        Assert.AreEqual(value, actual.Value);
        Assert.AreEqual(value, actual.ToString());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void Given_NullOrEmpty_When_New_Then_Throws(string value)
    {
        Assert.ThrowsExactly<SubscriberIdException>(() =>
            new SubscriberId(value));
    }

    [TestMethod]
    public void Given_StringLongerThanMaxLength_When_New_Then_Throws()
    {
        Assert.ThrowsExactly<SubscriberIdException>(() =>
            new SubscriberId(new string('x', SubscriberId.MaxLength + 1)));
    }

    [TestMethod]
    public void Given_Invalid_When_RequireValid_Then_Throws()
    {
        Assert.ThrowsExactly<SubscriberIdException>(
            () => SubscriberId.Invalid.RequireValid());
    }

    [TestMethod]
    public void Given_Valid_When_RequireValid_Then_Returns()
    {
        var expected = SubscriberId.New();
        var actual = expected.RequireValid();
        Assert.AreEqual(expected, actual);
    }
}
