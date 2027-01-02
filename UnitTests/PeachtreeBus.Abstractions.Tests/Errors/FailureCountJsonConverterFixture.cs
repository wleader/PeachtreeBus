using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Errors;

namespace PeachtreeBus.Abstractions.Tests.Errors;

[TestClass]
public class FailureCountJsonConverterFixture
    : JsonConverterFixture<FailureCount, int, FailureCount.FailureCountJsonConverter, FailureCountJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<FailureCount>> GetTestData()
    {
        yield return new(new(1), "1");
        yield return new(new(42), "42");
    }
}
