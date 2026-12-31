using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Abstractions.Tests.Subscriptions;

[TestClass]
public class SubscriberIdJsonConverterFixture
    : JsonConverterFixture<SubscriberId, string, SubscriberId.SubscriberIdJsonConverter, SubscriberIdJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<SubscriberId>> GetTestData()
    {
        const string value = "subscriber";
        yield return new(new(value), $"\"{value}\"");
    }
}
