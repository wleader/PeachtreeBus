using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.Core.Tests;

[TestClass]
public class FailureFixture
{
    [TestMethod]
    public void Given_Exception_Then_AssignableToFailureReason()
    {
        var ex = new Exception("fail");
        Failure r = ex;
        Assert.AreEqual("fail", r.Message);
        Assert.AreSame(ex, r.GetException());
    }

    [TestMethod]
    public void Given_String_Then_AssignableToFailureReason()
    {
        var message = "fail";
        Failure r = message;
        Assert.AreEqual("fail", r.Message);
        Assert.IsNull(r.GetException());
    }
    
    [TestMethod]
    public void Given_InnerFailureReason_When_Create_Then()
    {
        Failure inner = new Exception("inner");
        var outer = new MessageFailure("outer", inner);
        var expected = $"outer{Environment.NewLine}Inner failure: {inner}";
        Assert.AreEqual(expected, outer.ToString());
        Assert.AreSame(inner.GetException(), outer.GetException());
    }

    [TestMethod]
    public void Given_FailureReason_When_ToString_Then_Message()
    {
        Failure r = new MessageFailure("message");
        Assert.AreEqual("message", r.ToString());
    }
}