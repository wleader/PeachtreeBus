using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PeachtreeBus.Abstractions.Tests;

[AttributeUsage(AttributeTargets.Method)]
public class JsonConvertTestDataAttribute : Attribute, ITestDataSource
{
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo)
    {
        Assert.IsNotNull(methodInfo.DeclaringType, "DeclaringType is null");
        var genericArguments = methodInfo.DeclaringType.GetGenericArguments();
        Assert.IsGreaterThan(3, genericArguments.Length, "Expected Generic Arguments <TType, TConverter, TTest>.");
        var targetType = genericArguments[3];
        var targetMethod = targetType.GetMethod(nameof(IEnumerableJsonConvertTestData<>.GetTestData));
        Assert.IsNotNull(targetMethod, "GetTestData method not found.");
        var instance = Activator.CreateInstance(targetType);
        var result = targetMethod.Invoke(instance,[]);
        var resultType = typeof(JsonConvertTestData<>).MakeGenericType(genericArguments[0]);
        var enumerableType = typeof(IEnumerable<>).MakeGenericType(resultType);
        Assert.AreEqual(enumerableType, targetMethod.ReturnType, $"GetTestData does not return IEnumerable of {resultType}.");
        var enumerable = result as IEnumerable;
        Assert.IsNotNull(enumerable, "GetTestData result could not be cast as IEnumerable.");
        
        foreach (var item in enumerable) 
        {
            yield return [item];
        }
    }

    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data) =>
        data?.FirstOrDefault()?.ToString();
}

[ExcludeFromCodeCoverage(Justification = "Generated Code")]
public readonly record struct JsonConvertTestData<T>(T Value, string Serialized)
{
    public override string ToString() => Serialized;
}

public interface IEnumerableJsonConvertTestData<T>
{
    IEnumerable<JsonConvertTestData<T>> GetTestData();
}

// TTest is used via reflection so ReSharper can't see it
// ReSharper disable once UnusedTypeParameter
public abstract class JsonConverterFixture<TType, TSystem, TConverter, TTest>
    : IEnumerableJsonConvertTestData<TType>
    where TConverter : JsonConverter<TType>, new()
    where TTest : IEnumerableJsonConvertTestData<TType>, new()
{
    public abstract IEnumerable<JsonConvertTestData<TType>> GetTestData();

    private TConverter _converter = null!;
    private Utf8JsonWriter _writer = null!;
    private MemoryStream _writeStream = null!;

    [TestInitialize]
    public void Initialize()
    {
        _writeStream = new();
        _writer = new(_writeStream);
        _converter = new TConverter();
    }

    private string GetWriteBuffer() => Encoding.UTF8.GetString(
        _writeStream
            .GetBuffer()
            .AsSpan()
            .Slice(0, (int)_writeStream.Length));

    private JsonConvertTestData<TType> ToTestData(object[] arguments)
    {
        Assert.IsNotNull(arguments, "Arguments are null.");
        Assert.IsGreaterThan(0, arguments.Length, "Arguments are empty.");
        Assert.AreEqual(typeof(JsonConvertTestData<TType>), arguments[0].GetType(), "Argument Type incorrect.");
        return (JsonConvertTestData<TType>)arguments[0];
    }
    
    [TestMethod]
    [JsonConvertTestData]
    public void Given_Value_When_Write_Then_ResultIsSerialized(object[] arguments)
    {
        var testData = ToTestData(arguments);
        _converter.Write(_writer, testData.Value, JsonSerializerOptions.Default);
        _writer.Flush();
        var written = GetWriteBuffer();
        Assert.AreEqual(testData.Serialized, written);
    }
    
    [TestMethod]
    [JsonConvertTestData]
    public void Given_Serialized_When_Read_Then_ResultIsValue(object[] arguments)
    {
        var testData = ToTestData(arguments);
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(testData.Serialized));
        reader.Read();
        var deserialized = _converter.Read(ref reader, typeof(TSystem), JsonSerializerOptions.Default);
        Assert.AreEqual(testData.Value, deserialized);
    }
}