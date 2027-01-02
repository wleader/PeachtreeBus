using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Abstractions.Tests;
using PeachtreeBus.Data;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class SerializedDataJsonConverterFixture
    : JsonConverterFixture<SerializedData, string, SerializedData.SerializedDataJsonConverter, SerializedDataJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SerializedData>> GetTestData()
    {
        yield return new(new("serialized"), "\"serialized\"");
        yield return new(new("{\"value\":1}"), "\"{\\u0022value\\u0022:1}\"");
    }
}
