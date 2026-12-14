using System;
using System.Diagnostics.CodeAnalysis;
using Moq;

namespace PeachtreeBus.Testing;

public class MockSystemClock
{
    private static readonly DateTime DefaultNow = new (2026, 12, 13, 20, 59,49, 560, DateTimeKind.Utc);

    public Mock<ISystemClock> Mock { get; } = new();
    public ISystemClock Object => Mock.Object;

    public DateTime UtcNow { get; set; } = DefaultNow; 

    public MockSystemClock() => Reset();

    public void Reset()
    {
        Mock.Reset();
        Mock.SetupGet(x => x.UtcNow).Returns(() => UtcNow);
    }
}