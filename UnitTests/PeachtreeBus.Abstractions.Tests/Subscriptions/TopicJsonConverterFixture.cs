using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Abstractions.Tests.Subscriptions;

[TestClass]
public class TopicJsonConverterFixture
    : JsonConverterFixture<Topic, string, Topic.TopicJsonConverter, TopicJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<Topic>> GetTestData()
    {
        yield return new(new("topic"), "\"topic\"");
        yield return new(new("topic.with.dots"), "\"topic.with.dots\"");
    }
}
