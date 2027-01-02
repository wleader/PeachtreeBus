using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Exceptions;

namespace PeachtreeBus.Abstractions.Tests.ClassNames;

[TestClass]
public class ClassNameFixture
{
    [TestMethod]
    public void Given_Uninitialzied_When_ToString_Then_Throws()
    {
        Assert.ThrowsExactly<NotInitializedException>(() => ClassName.Uninitialized.ToString());
    }
}
