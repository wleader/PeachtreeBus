using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Data;

namespace PeachtreeBus.Abstractions.Tests.Data;

[TestClass]
public class SchemaNameJsonConverterFixture
    : JsonConverterFixture<SchemaName, string, SchemaName.SchemaNameJsonConverter, SchemaNameJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SchemaName>> GetTestData()
    {
        yield return new(new("schema_name"), "\"schema_name\"");
        yield return new(new("SchemaName"), "\"SchemaName\"");
    }
}
