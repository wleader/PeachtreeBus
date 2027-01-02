using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Queues;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Queues
{
    /// <summary>
    /// Proves the behavior of QueueWriter
    /// </summary>
    [TestClass]
    public class QueueWriterFixture
    {
        private QueueWriter _writer = null!;
        private readonly Mock<ISendPipelineInvoker> _pipelineInvoker = new();
        private readonly Mock<ISystemClock> _clock = new();
        private readonly ClassNameService _classNameService = new();

        private IQueueMessage _userMessage = null!;

        private ISendContext? _invokedContext;

        [TestInitialize]
        public void TestInitialize()
        {
            _clock.Reset();
            _clock.SetupGet(c => c.UtcNow).Returns(TestData.Now);

            _pipelineInvoker.Reset();

            _pipelineInvoker.Setup(x => x.Invoke(It.IsAny<SendContext>()))
                .Callback((ISendContext c) => _invokedContext = c);

            _userMessage = TestData.CreateQueueUserMessage();

            _writer = new QueueWriter(
                _clock.Object,
                _pipelineInvoker.Object,
                _classNameService);
        }

        /// <summary>
        /// Proves the message cannot be null.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Given_MessageIsNull_When_WriteMessage_Then_Throws()
        {
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
                _writer.WriteMessage(
                    TestData.DefaultQueueName,
                    null!));
        }

        /// <summary>
        /// Proves the supplied NotBefore is used
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Given_NotBefore_When_WriteMessage_ThenContextNotBeforeIsSet()
        {
            UtcDateTime notBefore = DateTime.UtcNow;
            await _writer.WriteMessage(
                TestData.DefaultQueueName,
                _userMessage,
                notBefore: notBefore);

            Assert.AreEqual(notBefore, _invokedContext?.NotBefore);
        }

        /// <summary>
        /// Proves the correct queue is used.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Given_Queue_When_WriteMessage_ContextDestinationIsSet()
        {
            var expected = new QueueName("FooBazQueue");
            await _writer.WriteMessage(
                expected,
                _userMessage);
            Assert.AreEqual(expected, _invokedContext?.Destination);
        }

        [TestMethod]
        public async Task Given_Priority_When_Publish_Then_PriorityIsSet()
        {
            await _writer.WriteMessage(
                TestData.DefaultQueueName,
                _userMessage,
                priority: 100);

            Assert.AreEqual(100, _invokedContext?.MessagePriority);
        }

        [TestMethod]
        public async Task Given_UserHeaders_When_Publish_Then_UserHeadersAreUsed()
        {
            await _writer.WriteMessage(
                TestData.DefaultQueueName,
                _userMessage,
                userHeaders: TestData.DefaultUserHeaders);

            Assert.AreSame(TestData.DefaultUserHeaders, _invokedContext?.UserHeaders);
        }

        [TestMethod]
        public async Task Given_CancellationToken_When_Publish_Then_CancellationTokenIsSetOnContext()
        {
            var cts = new CancellationTokenSource();
            await _writer.WriteMessage(
                TestData.DefaultQueueName,
                _userMessage,
                cancellationToken: cts.Token);
            
            Assert.AreEqual(cts.Token, _invokedContext!.CancellationToken);
        }
    }
}
