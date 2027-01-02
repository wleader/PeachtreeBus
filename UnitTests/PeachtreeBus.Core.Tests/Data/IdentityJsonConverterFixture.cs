using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Abstractions.Tests;
using PeachtreeBus.Data;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public class IdentityJsonConverterFixture
    : JsonConverterFixture<Identity, long, Identity.IdentityJsonConverter, IdentityJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<Identity>> GetTestData()
    {
        yield return new(new(1), "1");
        yield return new(new(42), "42");
    }
}
