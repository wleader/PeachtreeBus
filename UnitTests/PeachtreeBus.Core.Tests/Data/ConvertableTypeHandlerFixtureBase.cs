using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.Serialization;
using System.Data;
using SqlMapper = Dapper.SqlMapper;

namespace PeachtreeBus.Core.Tests.Data;

public abstract class ConvertableTypeHandlerFixtureBase<TDataType>
    where TDataType : new()
{
    private ConvertableHandler<TDataType> _convertableHandler = null!;
    private SerializableHandler<TDataType> _serializableHandler = null!;
    private readonly Mock<IDbDataParameter> _parameter = new();
    private readonly Mock<ISerializer> _serializer = new();
    private readonly TDataType _data = new();

    [TestInitialize]
    public void Initialize()
    {
        _serializer.Reset();
        _parameter.Reset();

        _serializer.Setup(s => s.Deserialize<TDataType>(It.IsAny<SerializedData>()))
            .Returns(_data);
        _serializer.Setup(s => s.Serialize(_data))
            .Returns(() => new("SERIALIZED_DATA"));

        _convertableHandler = new(_serializer.Object);
        _serializableHandler = new(_serializer.Object);
    }

    
    private void When_SetValue_Then_ParameterIsSetup(SqlMapper.ITypeHandler handler, object value)
    {
        handler.SetValue(_parameter.Object, value);
        _parameter.VerifySet(p => p.DbType = DbType.String, Times.Once);
        _parameter.VerifySet(p => p.Value = "SERIALIZED_DATA", Times.Once);
        _serializer.Verify(s => s.Serialize(_data), Times.Once);
        _serializer.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Given_Value_When_ConvertableSetValue_Then_ParameterIsSetup()
    {
        Convertable<TDataType> value = _data;
        When_SetValue_Then_ParameterIsSetup(_convertableHandler, value);
    }

    [TestMethod] public void Given_Value_When_SerializableSetValue_Then_ParameterIsSetup()
    {
        var value = new Serializable<TDataType>(_data);
        When_SetValue_Then_ParameterIsSetup(_serializableHandler, value);
    }

    private void Given_SerializeWillThrow_When_SetValue_Then_Throws(
        SqlMapper.ITypeHandler handler, object value)
    {
        var ex = new Exception();
        _serializer.Setup(s => s.Serialize(It.IsAny<TDataType>()))
            .Throws(ex);
        var thrown = Assert.ThrowsExactly<Exception>(() =>
            handler.SetValue(_parameter.Object, value));
        Assert.AreSame(ex, thrown);
    }
    
    [TestMethod]
    public void Given_SerializeWillThrow_When_ConvertableSetValue_Then_Throws()
    {
        Convertable<TDataType> value = _data;
        Given_SerializeWillThrow_When_SetValue_Then_Throws(_convertableHandler, value);
    }
    
    [TestMethod]
    public void Given_SerializeWillThrow_When_SerializableSetValue_Then_Throws()
    {
        var value = new Serializable<TDataType>(_data);
        Given_SerializeWillThrow_When_SetValue_Then_Throws(_serializableHandler, value);
    }

    [TestMethod]
    public void Given_Failures_When_SetValue_Then_Throws()
    {
        var value = new DeserializationFailed<TDataType>("failed");
        Assert.Throws<ArgumentException>(() => _convertableHandler.SetValue(_parameter.Object, value));
    }
    
    [TestMethod]
    public void Given_Value_When_ParseConvertable_Then_Result()
    {
        var result = _convertableHandler.Parse("SOURCE_DATA");
        Assert.IsTrue(result is Serializable<TDataType>);
        if (typeof(TDataType).IsValueType)
        {
            Assert.AreEqual(_data, result.Value);
        }
        else
        {
            Assert.AreSame(_data, result.Value);
        }
        _serializer.Verify(s => s.Deserialize<TDataType>(new("SOURCE_DATA")), Times.Once);
        _serializer.VerifyNoOtherCalls();
    }
    
    [TestMethod]
    [DataRow("", DisplayName = "Empty")]
    [DataRow(null, DisplayName = "Null")]
    public void Given_Value_When_ParseConvertable_Then_ResultIsDeserializationFailed(string value)
    {
        var result = _convertableHandler.Parse(value);
        Assert.IsTrue(result is DeserializationFailed<TDataType>);
    }

    [TestMethod]
    public void Given_DeserializeWillThrow_When_ParseConvertable_Then_ResultIsDeserializationFailed()
    {
        var ex = new FormatException();
        _serializer.Setup(s => s.Deserialize<TDataType>(It.IsAny<SerializedData>()))
            .Throws(ex);
        var result =  _convertableHandler.Parse("SOURCE_DATA");
        Assert.IsTrue(result is DeserializationFailed<TDataType>);
        Assert.AreSame(ex, result.Failure.GetException());
    }

    [TestMethod]
    public void Given_Value_When_ParseSerializable_Then_Throws()
    {
        // when reading from the database, the target type should always be Convertable<T>
        // and never Serializable<T>. 
        // If SerializableHandler<T>.Parse is being called, it because a programmer
        // made a mistake, and is trying to assign the result of a DB Read to Serializable
        // If deserialization fails, then the code would produce DeserializationFailed,
        // which is not assignable to a Serializable. If the type converter did return
        // a DeserializationFailed, an exception would happen later and the programmer may not
        // know why. The best the type handler can do is throw, and tell the  programmer
        // what to correct.
        Assert.Throws<InvalidOperationException>(() => _serializableHandler.Parse("SOURCE_DATA"));
    }
}
