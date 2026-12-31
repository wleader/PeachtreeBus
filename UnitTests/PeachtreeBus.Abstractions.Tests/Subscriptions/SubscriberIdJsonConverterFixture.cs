using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Abstractions.Tests.Subscriptions;

[TestClass]
public class SubscriberIdJsonConverterFixture
    : JsonConverterFixture<SubscriberId, Guid, SubscriberId.SubscriberIdJsonConverter, SubscriberIdJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SubscriberId>> GetTestData()
    {
        var value = Guid.Parse("5b792887-458d-4965-96d0-b824aef8bfa3");
        yield return new(new(value), $"\"{value:D}\"");
    }
}
