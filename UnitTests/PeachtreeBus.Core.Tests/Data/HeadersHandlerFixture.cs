using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.Serialization;
using System;
using System.Data;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class HeadersHandlerFixture
{
    private readonly Mock<IDbDataParameter> _parameter = new();
    private readonly Mock<ISerializer> _serializer = new();
    private HeadersHandler _handler = null!;

    [TestInitialize]
    public void Initialize()
    {
        _parameter.Reset();

        _serializer.Reset();
        _serializer
            .Setup(s => s.Serialize(It.IsAny<Headers>()))
            .Returns(new SerializedData("SERIALIZED_DATA"));
        _serializer
            .Setup(s => s.Deserialize<Headers>(
                It.Is<SerializedData>(d => !string.IsNullOrEmpty(d.Value))))
            .Returns(new Headers());

        _handler = new(_serializer.Object);
    }

    [TestMethod]
    public void Given_Value_When_SetValue_Then_ParameterIsSetup()
    {
        _handler.SetValue(_parameter.Object, new Headers());
        _parameter.VerifySet(p => p.DbType = DbType.String, Times.Once);
        _parameter.VerifySet(p => p.Value = "SERIALIZED_DATA", Times.Once);
    }

    [TestMethod]
    [DataRow("SERIALIZED_DATA", true, DisplayName = "Valid Data")]
    [DataRow("", false, DisplayName = "Empty Data")]
    [DataRow(null, false, DisplayName = "Null Data")]
    public void Given_Value_When_Parse_Then_HeadersAreReturned(
        string source,
        bool expectDeserialized)
    {
        var actual = _handler.Parse(source);
        Assert.IsNotNull(actual);
        Assert.AreEqual(expectDeserialized, actual.WasDeserialized);
        Assert.IsNull(actual.DeserializationException);
    }

    [TestMethod]
    public void Given_SerializerWillThrow_When_Parse_Then_ExceptionIsRecorded()
    {
        var expectedException = new FormatException();
        _serializer
            .Setup(s => s.Deserialize<Headers>(It.IsAny<SerializedData>()))
            .Throws(expectedException);

        var actual = _handler.Parse("SERIALIZED_DATA");
        Assert.IsFalse(actual.WasDeserialized);
        Assert.AreSame(expectedException, actual.DeserializationException);
    }
}