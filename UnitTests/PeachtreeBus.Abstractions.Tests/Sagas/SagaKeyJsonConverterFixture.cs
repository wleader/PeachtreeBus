using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Sagas;

namespace PeachtreeBus.Abstractions.Tests.Sagas;

[TestClass]
public class SagaKeyJsonConverterFixture
    : JsonConverterFixture<SagaKey, string, SagaKey.SagaKeyJsonConverter, SagaKeyJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SagaKey>> GetTestData()
    {
        yield return new(new("saga-key"), "\"saga-key\"");
        var value = new string('x', SagaKey.MaxLength);
        yield return new(new SagaKey(value), $"\"{value}\"");
    }
}
