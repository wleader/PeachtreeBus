using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Abstractions.Tests.TestClasses;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Subscriptions;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Subscriptions;

/// <summary>
/// Proves the behavior of SubscriptionPublisher
/// </summary>
[TestClass]
public class SubscribedPublisherFixture
{
    // the class under test.
    private SubscribedPublisher _publisher = null!;

    // Dependencies
    private readonly Mock<IPublishPipelineInvoker> _pipelineInvoker = new();
    private readonly Mock<ISystemClock> _clock = new();
    private readonly ClassNameService _classNameService = new();

    // a message to send.
    private TestSubscribedMessage _userMessage = null!;

    // stores the parameters to the AddMessage calls.
    private IPublishContext? _invokedContext;

    [TestInitialize]
    public void TestInitialize()
    {
        _pipelineInvoker.Reset();
        _clock.Reset();

        _clock.SetupGet(c => c.UtcNow).Returns(TestData.Now);

        _userMessage = TestData.CreateSubscribedUserMessage();

        _pipelineInvoker.Setup(x => x.Invoke(It.IsAny<PublishContext>()))
            .Callback((IPublishContext c) =>
            {
                _invokedContext = c;
            });

        _publisher = new SubscribedPublisher(
            _clock.Object,
            _pipelineInvoker.Object,
            _classNameService);
    }

    /// <summary>
    /// Proves message cannot be null
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Publish_ThrowsWhenMessageIsNull()
    {
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
            _publisher.Publish(
                TestData.DefaultTopic2,
                null!));
    }

    /// <summary>
    /// Proves NotBefore is defaulted
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Publish_PassesNullNotBefore()
    {
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage);
        Assert.IsNotNull(_invokedContext);
        Assert.AreEqual(TestData.Now, _invokedContext.NotBefore);
    }

    /// <summary>
    /// Proves NotBefore is used
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Publish_UsesProvidedNotBefore()
    {
        UtcDateTime notBefore = DateTime.UtcNow;
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage,
            notBefore);

        Assert.AreEqual(notBefore, _invokedContext?.NotBefore);
    }

    /// <summary>
    /// Proves DataAccess is used
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Given_Topic_When_Publish_Then_ContextTopicIsSet()
    {
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage);
        Assert.IsNotNull(_invokedContext);
        Assert.AreEqual(TestData.DefaultTopic, _invokedContext.Topic);
    }

    [TestMethod]
    public async Task Given_Priority_When_Publish_Then_ContextPriorityIsSet()
    {
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage,
            priority: 100);
        Assert.IsNotNull(_invokedContext);
        Assert.AreEqual(100, _invokedContext.MessagePriority);
    }

    [TestMethod]
    public async Task Given_UserHeaders_When_Publish_Then_ContextUserHeadersAreSet()
    {
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage,
            userHeaders: TestData.DefaultUserHeaders);
        Assert.AreSame(TestData.DefaultUserHeaders, _invokedContext?.UserHeaders);
    }

    [TestMethod]
    public async Task When_Publish_Then_PipelineInvokerIsInvoked()
    {
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage);

        _pipelineInvoker.Verify(x => x.Invoke(It.IsAny<PublishContext>()), Times.Once);
    }

    [TestMethod]
    public async Task When_Publish_Then_PipelineInvokerContextIsCorrect()
    {
        UtcDateTime notBefore = new DateTime(2025, 3, 16, 18, 35, 36, DateTimeKind.Utc);
        var userHeaders = new UserHeaders();
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage,
            notBefore,
            245,
            userHeaders);

        Assert.AreEqual(1, _pipelineInvoker.Invocations.Count);
        var context = _pipelineInvoker.Invocations[0].Arguments[0] as PublishContext;
        Assert.IsNotNull(context);
        Assert.AreSame(_userMessage, context.Message);
        Assert.AreSame(userHeaders, context.UserHeaders);
        Assert.AreEqual(245, context.MessagePriority);
        Assert.AreEqual(notBefore, context.NotBefore);
    }
    
    [TestMethod]
    public async Task Given_CancellationToken_When_Publish_Then_CancellationTokenIsSetOnTheContext()
    {
        var cts = new CancellationTokenSource();
        
        await _publisher.Publish(
            TestData.DefaultTopic,
            _userMessage,
            cancellationToken: cts.Token);

        _pipelineInvoker.Verify(x => x.Invoke(It.Is<PublishContext>(
            c => c.CancellationToken == cts.Token
            )), Times.Once);
    }
}