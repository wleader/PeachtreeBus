using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Core.Tests.Sagas;
using PeachtreeBus.Data;
using PeachtreeBus.Errors;
using PeachtreeBus.Serialization;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;
using PeachtreeBus.Testing.Subscriptions;
using RetryResult = PeachtreeBus.Errors.RetryResult;

namespace PeachtreeBus.Core.Tests.Subscriptions
{
    /// <summary>
    /// Proves the behavior of SubscribedReader
    /// </summary>
    [TestClass]
    public class SubscribedReaderFixture
    {
        private SubscribedReader _reader = null!;
        private readonly Mock<IBusDataAccess> _dataAccess = new();
        private readonly Mock<ILogger<SubscribedReader>> _log = new();
        private readonly Mock<IMeters> _meters = new();
        private readonly Mock<ISerializer> _serializer = new();
        private readonly Mock<ISystemClock> _clock = new();
        private readonly Mock<ISubscribedFailures> _failures = new();
        private readonly Mock<ISubscribedRetryStrategy> _retryStrategy = new();
        private readonly ClassNameService _classNameService = new();
        private readonly MockSubscriptionData _subscriptionData = new();

        private static readonly SubscriberId SubscriberId = new("reader-subscriber");

        private SubscribedData _nextMessage = null!;
        private Headers _nextMessageHeaders = null!;
        private TestSagaMessage1 _nextUserMessage = null!;
        private RetryResult _retryResult;
        private SubscribedContext _context = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            _dataAccess.Reset();
            _log.Reset();
            _meters.Reset();
            _serializer.Reset();
            _clock.Reset();
            _failures.Reset();
            _retryStrategy.Reset();
            _subscriptionData.Reset();

            _clock.SetupGet(x => x.UtcNow)
                .Returns(new DateTime(2022, 2, 22, 14, 22, 22, 222, DateTimeKind.Utc));

            _reader = new SubscribedReader(
                _dataAccess.Object,
                _serializer.Object,
                _log.Object,
                _meters.Object,
                _clock.Object,
                _failures.Object,
                _retryStrategy.Object,
                _classNameService,
                _subscriptionData.Object);

            _nextMessageHeaders = new()
            {
                MessageClass = new("PeachtreeBus.Core.Tests.Sagas.TestSagaMessage1, PeachtreeBus.Core.Tests")
            };

            _nextMessage = TestData.CreateSubscribedData(id: new(12345), priority: 24,
                subscriberId: SubscriberId,
                headers: _nextMessageHeaders);

            _subscriptionData.Given_CurrentSubscriberIds([SubscriberId]);

            _dataAccess.Setup(d => d.GetPendingSubscribed(_subscriptionData.CurrentSubscriberIds))
                .ReturnsAsync(() => _nextMessage);

            _nextUserMessage = new();
            _serializer.Setup(s => s.Deserialize(It.IsAny<SerializedData>(), typeof(TestSagaMessage1)))
                .Returns(() => _nextUserMessage);

            _retryStrategy.Setup(r =>
                    r.DetermineRetry(It.IsAny<SubscribedContext>(), It.IsAny<Exception>(), It.IsAny<FailureCount>()))
                .Returns(() => _retryResult);

            _context = TestData.CreateSubscribedContext(
                messageData: TestData.CreateSubscribedData(id: new(1234), notBefore: _clock.Object.UtcNow));
        }

        /// <summary>
        /// Proves the message is retried when failed.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Given_RetryStrategyReturnsRetry_When_Fail_Then_MessageIsUpdated()
        {
            var delay = TimeSpan.FromSeconds(5);
            _retryResult = new(true, delay);
            UtcDateTime expectedNotBefore = _clock.Object.UtcNow.Add(delay);
            var expectedId = _context.Data.Id;

            var exception = new ApplicationException();

            _dataAccess.Setup(d => d.UpdateMessage(_context.Data))
                .Callback((SubscribedData m) =>
                {
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.AreEqual(1, m.Retries);
                    Assert.AreEqual(expectedNotBefore, m.NotBefore);
                    Assert.AreSame(_context.Data, m);
                    Assert.AreSame(_context.Headers, m.Headers.Value);
                    Assert.AreEqual(exception.ToString(), m.Headers.Value.ExceptionDetails);
                });

            await _reader.Fail(_context, exception);

            _meters.Verify(c => c.RetryMessage(), Times.Once);
            _dataAccess.Verify(c => c.UpdateMessage(_context.Data), Times.Once);
        }

        /// <summary>
        /// proves the message is failed after retries
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Given_RetryStrategyReturnsFail_When_Fail_Then_MessageIsFailed()
        {
            _retryResult = new(false, TimeSpan.Zero);
            var exception = new ApplicationException();
            var expectedId = _context.Data.Id;

            _dataAccess.Setup(d => d.FailMessage(_context.Data))
                .Callback((SubscribedData m) =>
                {
                    Assert.AreSame(_context.Data, m);
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.AreSame(_context.Headers, m.Headers.Value);
                    Assert.AreEqual(exception.ToString(), m.Headers.Value.ExceptionDetails);
                });

            await _reader.Fail(_context, new ApplicationException());

            _meters.Verify(c => c.FailMessage(), Times.Once);
            _dataAccess.Verify(c => c.FailMessage(It.IsAny<SubscribedData>()), Times.Once);
        }

        /// <summary>
        /// Proves completed messages are completed
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Complete_Completes()
        {
            var now = _clock.Object.UtcNow;
            var expectedMessageId = _context.Data.Id;

            _dataAccess.Setup(d => d.CompleteMessage(_context.Data))
                .Callback((SubscribedData m) =>
                {
                    Assert.AreEqual(expectedMessageId, m.Id);
                    Assert.AreEqual(_clock.Object.UtcNow, m.Completed);
                });

            await _reader.Complete(_context);

            _dataAccess.Verify(d => d.CompleteMessage(_context.Data));

            Assert.AreEqual(now, _context.Data.Completed);
        }

        [TestMethod]
        public async Task GetNext_ReturnsNull()
        {
            _dataAccess.Setup(d => d.GetPendingSubscribed(_subscriptionData.CurrentSubscriberIds))
                .ReturnsAsync((SubscribedData?)null);
            var result = await _reader.GetNext();
            Assert.IsTrue(result is NoResult<SubscribedContext>);
        }

        /// <summary>
        /// Proves reads good messages.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task GetNext_GetsGoodMessage()
        {
            var result = await _reader.GetNext();
            Assert.IsTrue(result is Succeed<SubscribedContext>);
            var context = result.Value;
            Assert.AreSame(_nextMessageHeaders, context.Headers);
            Assert.AreSame(_nextMessage, context.Data);
            Assert.AreSame(_nextUserMessage, context.Message);
            Assert.AreEqual(SubscriberId, context.SubscriberId);
            Assert.AreEqual(_nextMessage.MessageId, context.MessageId);
            Assert.AreEqual(_nextMessage.Priority, context.MessagePriority);
        }

        [TestMethod]
        public async Task When_GetNext_Then_CancellationTokenIsProvidedToTheContext()
        {
            var cts = new CancellationTokenSource();
            var result = await _reader.GetNext(cts.Token);
            var context = result.Value;
            Assert.AreEqual(cts.Token, context.CancellationToken);
        }

        [TestMethod]
        public async Task GetNext_HandlesHeadersThatFailToDeserialize()
        {
            _nextMessage.Headers = new DeserializationFailed<Headers>("Failed");
            var result = await _reader.GetNext();
            Assert.IsTrue(result is UnusableResult<SubscribedContext>);
            var context = result.Value;
            Assert.AreSame(_nextMessage, context.Data);
            Assert.IsNull(context.Message);
            Assert.AreEqual(SubscriberId, context.SubscriberId);
            Assert.AreEqual(_nextMessage.MessageId, context.MessageId);
            Assert.AreEqual(_nextMessage.Priority, context.MessagePriority);
        }

        [TestMethod]
        public async Task GetNext_HandlesHeadersThatFailToDeserializeByException()
        {
            var ex = new Exception("Deserialization failed");
            _nextMessage.Headers = new DeserializationFailed<Headers>(ex);
            var result = await _reader.GetNext();
            Assert.IsTrue(result is UnusableResult<SubscribedContext>);
            var context = result.Value;
            Assert.AreSame(_nextMessage, context.Data);
            Assert.IsNull(context.Message);
            Assert.AreEqual(SubscriberId, context.SubscriberId);
            Assert.AreEqual(_nextMessage.MessageId, context.MessageId);
            Assert.AreEqual(_nextMessage.Priority, context.MessagePriority);
        }

        /// <summary>
        /// Proves when message class is unrecognized.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task GetNext_HandlesUnrecognizedMessageClass()
        {
            _nextMessageHeaders.MessageClass =
                new("PeachtreeBus.Tests.Sagas.TestSagaNotARealMessage, PeachtreeBus.Tests");

            var result = await _reader.GetNext();
            Assert.IsTrue(result is UnusableResult<SubscribedContext>);
            var context = result.Value;
            Assert.AreSame(_nextMessageHeaders, context.Headers);
            Assert.AreSame(_nextMessage, context.Data);
            Assert.IsNull(context.Message);
            Assert.AreEqual(SubscriberId, context.SubscriberId);
            Assert.AreEqual(_nextMessage.MessageId, context.MessageId);
            Assert.AreEqual(_nextMessage.Priority, context.MessagePriority);
        }

        /// <summary>
        /// Proves when body is unserializable
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task GetNext_HandlesUnserializableMessageBody()
        {
            _serializer.Setup(s => s.Deserialize(It.IsAny<SerializedData>(), typeof(TestSagaMessage1)))
                .Throws(new Exception("Test Exception"));

            var result = await _reader.GetNext();
            Assert.IsTrue(result is UnusableResult<SubscribedContext>);
            var context = result.Value;
            Assert.IsNotNull(context);
            Assert.AreSame(_nextMessageHeaders, context.Headers);
            Assert.AreSame(_nextMessage, context.Data);
            Assert.IsNull(context.Message);
            Assert.AreEqual(SubscriberId, context.SubscriberId);
            Assert.AreEqual(_nextMessage.MessageId, context.MessageId);
            Assert.AreEqual(_nextMessage.Priority, context.MessagePriority);
        }

        [TestMethod]
        public async Task Given_RetryStrategyReturnsFail_When_Fail_Then_ErrorHandlerIsInvoked()
        {
            _retryResult = new(false, TimeSpan.Zero);
            var exception = new ApplicationException();
            await _reader.Fail(_context, exception);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Once());
        }

        [TestMethod]
        public async Task Given_RetryStrategyReturnsRetry_When_Fail_Then_ErrorHandlerIsNotInvoked()
        {
            _retryResult = new(true, TimeSpan.FromSeconds(5));
            var exception = new ApplicationException();
            await _reader.Fail(_context, exception);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Never());
        }

        [TestMethod]
        public async Task Given_UnusableResultWithoutHeaders_When_FailImmediately_Then_FailureProcess()
        {
            var exception = new Exception("Test Exception");
            _context.Data.Headers = new DeserializationFailed<Headers>("Sad Face");
            var readResult = new UnusableResult<SubscribedContext>(exception, _context);

            var expectedId = _context.Data.Id;
            _dataAccess.Setup(d => d.FailMessage(_context.Data))
                .Callback((SubscribedData m) =>
                {
                    Assert.AreSame(_context.Data, m);
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.IsTrue(m.Headers.IsSuccess); // headers get replaced
                    Assert.IsNotNull(_context.Headers.ExceptionDetails);
                });

            await _reader.FailImmediately(readResult);

            _meters.Verify(c => c.FailMessage(), Times.Once);
            _dataAccess.Verify(c => c.FailMessage(It.IsAny<SubscribedData>()), Times.Once);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Never());
        }

        [TestMethod]
        public async Task Given_UnusableResultWithHeaders_When_FailImmediately_Then_FailureProcess()
        {
            var exception = new Exception("Test Exception");
            _context.Data.Headers = new Serializable<Headers>(new());
            var readResult = new UnusableResult<SubscribedContext>(exception, _context);

            var expectedId = _context.Data.Id;
            _dataAccess.Setup(d => d.FailMessage(_context.Data))
                .Callback((SubscribedData m) =>
                {
                    Assert.AreSame(_context.Data, m);
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.AreSame(_context.Headers, m.Headers.Value);
                    Assert.IsNotNull(_context.Headers.ExceptionDetails);
                });

            await _reader.FailImmediately(readResult);

            _meters.Verify(c => c.FailMessage(), Times.Once);
            _dataAccess.Verify(c => c.FailMessage(It.IsAny<SubscribedData>()), Times.Once);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Never());
        }
    }
}