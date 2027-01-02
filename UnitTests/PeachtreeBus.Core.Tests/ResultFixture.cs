using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.Core.Tests;

[TestClass]
public class ResultFixture
{
    private static readonly MessageFailure Failure = new MessageFailure("fail");
    
    [TestMethod]
    public void Given_Succeed_Then()
    {
        var o = new object();
        var s = new Succeed<object>(o);
        Assert.IsTrue(s.IsSuccess);
        Assert.IsFalse(s.IsFailure);
        Assert.AreSame(o, s.Value);
        Assert.Throws<InvalidOperationException>(() => s.Failure);
    }

    [TestMethod]
    public void Given_Fail_Then()
    {
        var f = new Fail<object>(Failure);
        Assert.IsTrue(f.IsFailure);
        Assert.IsFalse(f.IsSuccess);
        Assert.AreSame(Failure, f.Failure);
        Assert.Throws<InvalidOperationException>(() => f.Value);
    }

    [TestMethod]
    public void Given_NoResult_Then()
    {
        var n = new NoResult<object>();
        Assert.IsFalse(n.IsSuccess);
        Assert.IsFalse(n.IsFailure);
        Assert.Throws<InvalidOperationException>(() => n.Value);
        Assert.Throws<InvalidOperationException>(() => n.Failure);
    }

    [TestMethod]
    public void Given_UnusableResult_Then()
    {
        var o = new object();
        var u = new UnusableResult<object>(Failure, o);
        Assert.IsTrue(u.IsFailure);
        Assert.IsFalse(u.IsSuccess);
        Assert.AreSame(Failure, u.Failure);
        Assert.AreSame(o, u.Value);
    }

    [TestMethod]
    public void Given_Value_Then_AssignableToResult()
    {
        Result<object> result = new object();
        Assert.IsTrue(result is Succeed<object>);

        result = Failure;
        Assert.IsTrue(result is Fail<object>);

        result = new Exception("fail");
        Assert.IsTrue(result is Fail<object>);

        result = "fail";
        Assert.IsTrue(result is Fail<object>);
    }
}