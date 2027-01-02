using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Data;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class ConvertableFixture
{
    [TestMethod]
    public void Given_SerializableThen()
    {
        var o = new object();
        var s = new Serializable<object>(o);
        Assert.IsTrue(s.IsSuccess);
        Assert.IsFalse(s.IsFailure);
        Assert.AreSame(o, s.Value);
        Assert.Throws<InvalidOperationException>(() => s.Failure);
    }

    [TestMethod]
    public void Given_DeserializationFailed_Then()
    {
        Failure r =  "fail";
        var f = new DeserializationFailed<object>(r);
        Assert.IsTrue(f.IsFailure);
        Assert.IsFalse(f.IsSuccess);
        Assert.AreSame(r, f.Failure);
        Assert.Throws<InvalidOperationException>(() => f.Value);
    }

    [TestMethod]
    public void Given_Value_Then_AssignableToResult()
    {
        Result<object> result = new object();
        Assert.IsTrue(result is Succeed<object>);

        result = new MessageFailure("fail");
        Assert.IsTrue(result is Fail<object>);

        result = new Exception("fail");
        Assert.IsTrue(result is Fail<object>);

        result = "fail";
        Assert.IsTrue(result is Fail<object>);
    }
}