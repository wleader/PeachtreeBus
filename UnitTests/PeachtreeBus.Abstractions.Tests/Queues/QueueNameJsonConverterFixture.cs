using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Queues;

namespace PeachtreeBus.Abstractions.Tests.Queues;

[TestClass]
public class QueueNameJsonConverterFixture
    : JsonConverterFixture<QueueName, string, QueueName.QueueNameJsonConverter, QueueNameJsonConverterFixture>
{
    public override IEnumerable<JsonConvertTestData<QueueName>> GetTestData()
    {
        yield return new(new("queue"), "\"queue\"");
        yield return new(new("queue.name"), "\"queue.name\"");
    }
}
