using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Data;

namespace PeachtreeBus.Abstractions.Tests.Data;

[TestClass]
public class UniqueIdentityJsonConverterFixture
    : JsonConverterFixture<UniqueIdentity, Guid, UniqueIdentity.UniqueIdentityJsonConverter, UniqueIdentityJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<UniqueIdentity>> GetTestData()
    {
        var value = Guid.Parse("5b792887-458d-4965-96d0-b824aef8bfa3");
        yield return new(new(value), $"\"{value:D}\"");
    }
}
