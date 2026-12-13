using Moq;

namespace PeachtreeBus.Testing;

public class MockBusConfiguration
{
    public Mock<IBusConfiguration> Mock { get; } = new(); 

    public IBusConfiguration Object => Mock.Object;

    public MockBusConfiguration() => Reset();

    public void Reset()
    {
        Mock.Reset();
    }

    public void Given_SubscriptionConfiguration(SubscriptionConfiguration? subscriptionConfiguration)
    {
        Mock.SetupGet(x => x.SubscriptionConfiguration)
            .Returns(subscriptionConfiguration);
    }
}
 