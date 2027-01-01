using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Core.Tests.Telemetry;
using PeachtreeBus.Data;
using PeachtreeBus.Exceptions;
using PeachtreeBus.Serialization;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class PublishPipelineFinalStepFixture
{
    // the class under test.
    private PublishPipelineFinalStep _step = null!;

    // Dependencies
    private readonly Mock<IBusDataAccess> _dataAccess = new();
    private readonly Mock<IMeters> _meters = new();
    private readonly Mock<ISerializer> _serializer = new();
    private readonly Mock<ISystemClock> _clock = new();
    private BusConfiguration _configuration = null!;

    // a message to send.
    private PublishContext _context = null!;

    // stores the parameters to the AddMessage calls.
    private SubscribedData? _publishedMessage;
    private Topic? _publishedTopic;
    private long _publishResult = 1;

    [TestInitialize]
    public void TestInitialize()
    {
        _dataAccess.Reset();
        _meters.Reset();
        _serializer.Reset();
        _clock.Reset();
        _configuration = TestData.CreateBusConfiguration();

        _publishedMessage = null;
        _publishedTopic = null;

        _clock.SetupGet(c => c.UtcNow).Returns(() => TestData.Now);

        _dataAccess.Setup(d => d.Publish(It.IsAny<SubscribedData>(), It.IsAny<Topic>()))
            .Callback((SubscribedData m, Topic c) =>
            {
                _publishedMessage = m;
                _publishedTopic = c;
            })
            .ReturnsAsync(() => _publishResult);

        var userMessage = TestData.CreateSubscribedUserMessage();

        _context = new()
        {
            Data = new()
            {
                ValidUntil = TestData.Now.AddDays(1),
                MessageId = UniqueIdentity.New(),
                Body = new("{}"),
                Priority = 0,
                Enqueued = TestData.Now,
                NotBefore = TestData.Now,
                Headers = new Headers
                {
                    MessageClass = userMessage.GetType().GetClassName()
                },
                Topic = TestData.DefaultTopic,
            },
            Message = userMessage,
            CancellationToken = CancellationToken.None,
        };

        _serializer.Setup(x => x.Serialize(_context.Message, _context.Message.GetType()))
            .Returns(TestData.DefaultBody);

        _step = new PublishPipelineFinalStep(
            _clock.Object,
            _configuration,
            _serializer.Object,
            _dataAccess.Object,
            _meters.Object);
    }

    /// <summary>
    /// Proves message cannot be null
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_ThrowsWhenContextMessageIsNull()
    {
        _context.Message = null!;
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
            _step.Invoke(_context, null!));
    }

    /// <summary>
    /// Proves Header is set.
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_SetsTypeOnHeaders()
    {
        await _step.Invoke(_context, null!);
        Assert.AreEqual(new("PeachtreeBus.Abstractions.Tests.TestClasses.TestSubscribedMessage, PeachtreeBus.Abstractions.Tests"),
            _publishedMessage?.Headers.Value.MessageClass);
    }

    /// <summary>
    /// Proves NotBefore is used
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_UsesProvidedNotBefore()
    {
        UtcDateTime notBefore = DateTime.UtcNow;
        _context.NotBefore = notBefore;

        await _step.Invoke(_context, null!);

        Assert.AreEqual(notBefore, _publishedMessage?.NotBefore);
    }

    /// <summary>
    /// Proves Enqueued is set.
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_SetsEnqueuedToUtcNow()
    {
        await _step.Invoke(_context, null!);
        Assert.AreEqual(_clock.Object.UtcNow, _publishedMessage?.Enqueued);
    }

    /// <summary>
    /// Proves that completed defaults to null
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_SetsCompletedToNull()
    {
        await _step.Invoke(_context, null!);

        Assert.IsNotNull(_publishedMessage);
        Assert.IsNull(_publishedMessage.Completed);
    }

    /// <summary>
    /// Proves that failed defaults to null.
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_SetsFailedToNull()
    {
        await _step.Invoke(_context, null!);

        Assert.IsNotNull(_publishedMessage);
        Assert.IsNull(_publishedMessage.Failed);
    }

    /// <summary>
    /// proves retries defaults to zero.
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_SetsRetriesToZero()
    {
        await _step.Invoke(_context, null!);

        Assert.IsNotNull(_publishedMessage);
        Assert.AreEqual(0, _publishedMessage.Retries);
    }

    /// <summary>
    /// Proves Body is serialized
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Invoke_UsesBodyFromSerializer()
    {
        await _step.Invoke(_context, null!);
        Assert.AreEqual(TestData.DefaultBody, _publishedMessage?.Body);
    }

    /// <summary>
    /// Proves Perf counters are used.
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(10)]
    [DataRow(long.MaxValue)]
    public async Task Invoke_SetsContextRecipientCount(long count)
    {
        _publishResult = count;

        await _step.Invoke(_context, null!);

        _meters.Verify(c => c.SentMessage(count), Times.Once);
        Assert.AreEqual(count, _context.RecipientCount);
    }

    /// <summary>
    /// Proves DataAccess is used
    /// </summary>
    /// <returns></returns>
    [TestMethod]
    public async Task Given_Topic_When_Invoke_Then_TopicIsUsed()
    {
        _context.Data.Topic = TestData.DefaultTopic;
        await _step.Invoke(_context, null!);

        Assert.IsTrue(_publishedTopic.HasValue);
        Assert.AreEqual(TestData.DefaultTopic, _publishedTopic!.Value);
    }

    [TestMethod]
    public async Task Given_MessageIsNotISubscribedMessage_When_Invoke_Then_ThrowsUsefulException()
    {
        _context.Message = new object();
        await Assert.ThrowsExactlyAsync<TypeIsNotISubscribedMessageException>(() =>
            _step.Invoke(_context, null!));
    }

    [TestMethod]
    public async Task Given_Priority_When_Invoke_Then_PriorityIsSet()
    {
        _context.MessagePriority = 100;
        await _step.Invoke(_context, null!);

        Assert.AreEqual(100, _publishedMessage?.Priority);
    }

    [TestMethod]
    public async Task Given_UserHeaders_When_Invoke_Then_UserHeadersAreUsed()
    {
        _context.Data.Headers.Value.UserHeaders = TestData.DefaultUserHeaders;
        await _step.Invoke(_context, null!);
        Assert.AreSame(_context.UserHeaders, _publishedMessage?.Headers.Value.UserHeaders);
    }

    [TestMethod]
    public async Task When_Invoke_Then_ValidUntilUsesConfiguration()
    {
        var expectedValidUntil = _clock.Object.UtcNow.Add(_configuration.PublishConfiguration.Lifespan);

        await _step.Invoke(_context, null!);

        Assert.AreEqual(expectedValidUntil, _publishedMessage?.ValidUntil);
    }

    [TestMethod]
    public async Task When_Invoke_Then_Activity()
    {
        using var listener = new TestActivityListener(ActivitySources.Messaging);

        await _step.Invoke(_context, null);

        var activity = listener.ExpectOneCompleteActivity();
        SendActivityFixture.AssertActivity(activity, _context);
    }
}
