using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Sagas;

namespace PeachtreeBus.Abstractions.Tests.Sagas;

[TestClass]
public class SagaNameJsonConverterFixture
    : JsonConverterFixture<SagaName, string, SagaName.SagaNameJsonConverter, SagaNameJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SagaName>> GetTestData()
    {
        yield return new(new("saga_name"), "\"saga_name\"");
        yield return new(new("SagaName"), "\"SagaName\"");
    }
}
