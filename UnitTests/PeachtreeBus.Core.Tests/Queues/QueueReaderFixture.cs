using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Core.Tests.Sagas;
using PeachtreeBus.Data;
using PeachtreeBus.Errors;
using PeachtreeBus.Queues;
using PeachtreeBus.Sagas;
using PeachtreeBus.Serialization;
using PeachtreeBus.Telemetry;
using PeachtreeBus.Testing;
using System;
using System.Threading;
using System.Threading.Tasks;
using RetryResult = PeachtreeBus.Errors.RetryResult;

namespace PeachtreeBus.Core.Tests.Queues;

[TestClass]
public class QueueReaderFixture
{
    private QueueReader _reader = null!;
    private readonly Mock<IBusDataAccess> _dataAccess = new();
    private readonly Mock<ILogger<QueueReader>> _log = new();
    private readonly Mock<IMeters> _meters = new();
    private readonly Mock<ISerializer> _serializer = new();
    private readonly Mock<IQueueFailures> _failures = new();
    private readonly Mock<IQueueRetryStrategy> _retryStrategy = new();
    private readonly MockSystemClock _clock = new();
    private readonly ClassNameService _classNameService = new();

    private QueueContext _context = null!;

    private QueueData _getPendingResult = null!;
    private TestSagaMessage1 _deserializeMessageResult = null!;
    private RetryResult _determineRetryResult;
    private SerializedData _serializeSagaDataResult;

    [TestInitialize]
    public void TestInitialize()
    {
        _clock.Reset();

        // default mock return values.
        _deserializeMessageResult = new();
        _determineRetryResult = new(true, TimeSpan.Zero);
        _serializeSagaDataResult = TestData.DefaultSagaData;
        _getPendingResult = TestData.CreateQueueData(
            id: new(678890),
            priority: 12,
            headers: new() { MessageClass = typeof(TestSagaMessage1).GetClassName() });
        _context = TestData.CreateQueueContext(
            messageData: TestData.CreateQueueData(
                id: new(12345),
                notBefore: _clock.UtcNow));

        _dataAccess.Reset();
        _log.Reset();
        _meters.Reset();
        _serializer.Reset();
        _failures.Reset();
        _retryStrategy.Reset();

        _serializer.Setup(s => s.Serialize(It.IsAny<object>(), typeof(TestSagaData)))
            .Returns(() => _serializeSagaDataResult);

        _dataAccess.Setup(d => d.GetPendingQueued(TestData.DefaultQueueName))
            .ReturnsAsync(() => _getPendingResult);

        _serializer.Setup(s => s.Deserialize(It.IsAny<SerializedData>(), typeof(TestSagaMessage1)))
            .Returns(() => _deserializeMessageResult);

        _retryStrategy.Setup(r => r.DetermineRetry(It.IsAny<QueueContext>(), It.IsAny<Exception>(), It.IsAny<FailureCount>()))
            .Returns(() => _determineRetryResult);

        _reader = new QueueReader(
            _dataAccess.Object,
            _log.Object,
            _meters.Object,
            _serializer.Object,
            _clock.Object,
            _failures.Object,
            _retryStrategy.Object,
            _classNameService);
    }

    [TestMethod]
    public async Task Given_DataAccessUpdateThrows_When_Delay_Throws()
    {
        _dataAccess.Setup(d => d.UpdateMessage(It.IsAny<QueueData>(), It.IsAny<QueueName>()))
            .Throws(new ApplicationException());

        await Assert.ThrowsExactlyAsync<ApplicationException>(() =>
            _reader.DelayMessage(_context, 1000));
    }

    [TestMethod]
    public async Task When_Delay_Then_DataAccessUpdate()
    {
        var expectedTime = _context.Data.NotBefore.AddMilliseconds(1000);

        _dataAccess.Setup(x => x.UpdateMessage(_context.Data, _context.SourceQueue))
            .Callback((QueueData m, QueueName _) =>
            {
                Assert.AreEqual(expectedTime, m.NotBefore);
            })
            .Returns(Task.CompletedTask);

        await _reader.DelayMessage(_context, 1000);

        _dataAccess.Verify(x => x.UpdateMessage(_context.Data, _context.SourceQueue), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
    }

    [TestMethod]
    public async Task Given_SagaComplete_When_SaveSaga_Then_DeletesCompleteSaga()
    {
        var expectedKey = _context.SagaKey;
        var testSaga = new TestSaga { SagaComplete = true };

        await _reader.SaveSaga(testSaga, _context);

        _dataAccess.Verify(d => d.DeleteSagaData(testSaga.SagaName, expectedKey), Times.Once);
    }

    [TestMethod]
    public async Task Given_NoExistingSagaData_When_SaveSaga_Then_InsertsNewSagaData()
    {
        _context.SagaKey = TestData.DefaultSagaKey;
        _context.SagaData = null;

        var testSaga = new TestSaga { SagaComplete = false };

        _dataAccess.Setup(d => d.InsertSagaData(It.IsAny<SagaData>(), testSaga.SagaName))
            .Callback((SagaData d, SagaName _) =>
            {
                Assert.AreSame(_context.SagaData, d);
                Assert.AreEqual(TestData.DefaultSagaData, d.Data);
                Assert.AreEqual(TestData.DefaultSagaKey, d.Key);
                Assert.AreEqual(_clock.UtcNow, d.MetaData.Value.Started.Value);
                Assert.AreEqual(_clock.UtcNow, d.MetaData.Value.LastMessageTime.Value);
            })
            .Returns(Task.FromResult<Identity>(new(1)));

        await _reader.SaveSaga(testSaga, _context);

        Assert.IsNotNull(_context.SagaData);
        _dataAccess.Verify(d => d.InsertSagaData(_context.SagaData, testSaga.SagaName), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
    }

    [TestMethod]
    public async Task Given_ExistingSagaData_When_SaveSaga_Then_UpdatesExistingSagaData()
    {
        var sagaDataId = new Identity(100);

        _context.SagaKey = TestData.DefaultSagaKey;
        _context.SagaData = new()
        {
            Key = _context.SagaKey,
            Data = new("DataToBeReplaced"),
            Id = sagaDataId,
            SagaId = UniqueIdentity.New(),
            MetaData = TestData.CreateSagaMetaData(
                lastMessageTime: _clock.UtcNow.AddDays(-1)),
            Blocked = false,
        };

        var testSaga = new TestSaga { SagaComplete = false };

        _dataAccess.Setup(d => d.UpdateSagaData(_context.SagaData, testSaga.SagaName))
            .Callback((SagaData data, SagaName _) =>
            {
                Assert.AreEqual(_clock.UtcNow, data.MetaData.Value.LastMessageTime.Value);
                Assert.AreEqual(TestData.DefaultSagaData, data.Data);
                Assert.AreEqual(TestData.DefaultSagaKey, data.Key);
                Assert.AreEqual(sagaDataId, data.Id);
            });

        await _reader.SaveSaga(testSaga, _context);

        _dataAccess.Verify(d => d.UpdateSagaData(_context.SagaData, testSaga.SagaName), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
    }

    [TestMethod]
    public async Task Given_GetSagaDataReturnsNull_When_LoadSaga_Then_NewSagaDataIsCreated()
    {
        var testSaga = new TestSaga() { Data = null! };
        _context.SagaKey = TestData.DefaultSagaKey;

        _dataAccess.Setup(d => d.GetSagaData(testSaga.SagaName, _context.SagaKey))
            .ReturnsAsync((SagaData)null!);

        await _reader.LoadSaga(testSaga, _context);

        _serializer.Verify(d => d.Deserialize(It.IsAny<SerializedData>(), typeof(TestSagaData)), Times.Never);
        Assert.IsNotNull(testSaga.Data);
    }

    [TestMethod]
    public async Task Given_GetSagaDataReturnsValue_When_LoadSaga_Then_DataIsDeserialized()
    {
        var testSaga = new TestSaga();

        _context.SagaKey = TestData.DefaultSagaKey;
        var sagaData = new SagaData()
        {
            Blocked = false,
            Data = TestData.DefaultSagaData,
            Key = _context.SagaKey,
            SagaId = UniqueIdentity.New(),
            MetaData = TestData.CreateSagaMetaData(),
        };
        _dataAccess.Setup(d => d.GetSagaData(testSaga.SagaName, _context.SagaKey))
            .ReturnsAsync(sagaData);

        var data = new TestSagaData();
        _serializer.Setup(s => s.Deserialize(sagaData.Data, typeof(TestSagaData))).Returns(data);

        await _reader.LoadSaga(testSaga, _context);

        Assert.AreSame(data, testSaga.Data);
    }

    [TestMethod]
    public async Task Given_SagaBlocked_When_LoadSaga_Then_DataPropertyIsNull()
    {
        _context.SagaKey = TestData.DefaultSagaKey;

        var testSaga = new TestSaga { Data = null! };

        var sagaData = new SagaData
        {
            Blocked = true,
            Data = TestData.DefaultSagaData,
            Key = TestData.DefaultSagaKey,
            MetaData = TestData.CreateSagaMetaData(),
            SagaId = UniqueIdentity.New(),
        };

        _dataAccess.Setup(d => d.GetSagaData(testSaga.SagaName, _context.SagaKey))
            .ReturnsAsync(sagaData);

        await _reader.LoadSaga(testSaga, _context);

        _serializer.Verify(s => s.Deserialize(sagaData.Data, typeof(TestSagaData)), Times.Never);
        Assert.IsNull(testSaga.Data);
        Assert.IsTrue(_context.SagaData!.Blocked);
    }

    [TestMethod]
    public async Task Given_RetryStrategyReturnsRetry_When_MessageFails_Then_MessageIsUpdated()
    {
        var delay = TimeSpan.FromSeconds(5);
        _determineRetryResult = new(true, delay);
        _context.Data.Retries = 0;
        UtcDateTime expectedNotBefore = _clock.UtcNow.Add(delay);

        var exception = new ApplicationException();

        _dataAccess.Setup(c => c.UpdateMessage(_context.Data, _context.SourceQueue))
            .Callback((QueueData m, QueueName _) =>
            {
                Assert.AreEqual(1, m.Retries);
                Assert.AreEqual(expectedNotBefore, m.NotBefore);
                Assert.AreSame(_context.Headers, m.Headers.Value);
                Assert.AreEqual(exception.ToString(), m.Headers.Value.ExceptionDetails);
            })
            .Returns(Task.CompletedTask);

        await _reader.Fail(_context, exception);

        _dataAccess.Verify(d => d.UpdateMessage(_context.Data, _context.SourceQueue), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
    }

    [TestMethod]
    public async Task Given_RetryStrategyReturnsFail_When_Fail_Then_MessagesIsFailed()
    {
        _determineRetryResult = new(false, TimeSpan.FromHours(1));
        var expectedMessageId = _context.Data.Id;
        var exception = new ApplicationException();

        _dataAccess.Setup(c => c.FailMessage(_context.Data, _context.SourceQueue))
            .Callback((QueueData m, QueueName _) =>
            {
                Assert.AreEqual(expectedMessageId, m.Id);
                Assert.AreEqual(exception.ToString(), m.Headers.Value.ExceptionDetails);
            })
            .Returns(Task.CompletedTask);

        await _reader.Fail(_context, new ApplicationException());

        _dataAccess.Verify(d => d.FailMessage(_context.Data, _context.SourceQueue), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
        _meters.Verify(c => c.FailMessage(), Times.Once);
    }

    [TestMethod]
    public async Task When_Complete_Then_Completes()
    {
        _dataAccess.Setup(d => d.CompleteMessage(_context.Data, _context.SourceQueue))
            .Callback((QueueData m, QueueName _) =>
            {
                Assert.AreEqual(_clock.UtcNow, m.Completed);
            })
            .Returns(Task.CompletedTask);

        await _reader.Complete(_context);

        _meters.Verify(c => c.CompleteMessage(), Times.Once);
        _dataAccess.Verify(d => d.CompleteMessage(_context.Data, _context.SourceQueue), Times.Once);
        Assert.AreEqual(1, _dataAccess.Invocations.Count);
    }

    [TestMethod]
    public async Task Given_GetPendingReturnsNull_When_GetNext_Then_ReturnsNull()
    {
        _dataAccess.Setup(d => d.GetPendingQueued(TestData.DefaultQueueName))
            .ReturnsAsync((QueueData)null!);
        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is NoResult<QueueContext>);
    }

    [TestMethod]
    public async Task Given_ValidData_When_GetNext_Then_ContextSetup()
    {
        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is Succeed<QueueContext>);
        var context = result.Value;
        Assert.IsNotNull(context);
        Assert.AreSame(_getPendingResult, context.Data);
        Assert.AreEqual(TestData.DefaultQueueName, context.SourceQueue);
        Assert.IsFalse(context.SagaBlocked);
        Assert.AreSame(_deserializeMessageResult, context.Message);
    }

    [TestMethod]
    public async Task Given_CancellationToken_When_GetNext_Then_ContextHasCancellationToken()
    {
        var cts = new CancellationTokenSource();
        var context = await _reader.GetNext(TestData.DefaultQueueName, cts.Token);
        Assert.AreEqual(cts.Token, context.Value.CancellationToken);
    }

    [TestMethod]
    public async Task Given_HeadersThatFailToDeserialize_When_GetNext_Then_ContextSetup_And_ContextMessageIsNull()
    {
        _getPendingResult.Headers = new DeserializationFailed<Headers>("Failed");

        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is UnusableResult<QueueContext>);
        var context = result.Value;
        Assert.AreSame(_getPendingResult, context.Data);
        Assert.AreEqual(TestData.DefaultQueueName, context.SourceQueue);
        Assert.IsFalse(context.SagaBlocked);
        Assert.IsNull(context.Message);
    }
    
    [TestMethod]
    public async Task Given_HeadersThatFailToDeserializeWithException_When_GetNext_Then_ContextSetup_And_ContextMessageIsNull()
    {
        _getPendingResult.Headers = new DeserializationFailed<Headers>(new FormatException());

        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is UnusableResult<QueueContext>);
        var context = result.Value;
        Assert.AreSame(_getPendingResult, context.Data);
        Assert.AreEqual(TestData.DefaultQueueName, context.SourceQueue);
        Assert.IsFalse(context.SagaBlocked);
        Assert.IsNull(context.Message);
    }

    [TestMethod]
    public async Task Given_UnrecognizedMessageClass_When_GetNext_Then_ContextSetup_And_ContextMessageIsNull()
    {
        _getPendingResult.Headers = new Headers
        {
            MessageClass = new("PeachtreeBus.Tests.Sagas.TestSagaNotARealMessage, PeachtreeBus.Tests")
        };

        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is UnusableResult<QueueContext>);
        var context = result.Value;
        Assert.IsNotNull(context);
        Assert.AreSame(_getPendingResult, context.Data);
        Assert.AreEqual(TestData.DefaultQueueName, context.SourceQueue);
        Assert.IsFalse(context.SagaBlocked);
        Assert.IsNull(context.Message);
    }

    [TestMethod]
    public async Task Given_BodyThatFailsToDeserialize_When_GetNext_Then_ContextSetup_And_ContextMessageIsNull()
    {
        _serializer.Setup(s => s.Deserialize(It.IsAny<SerializedData>(), typeof(TestSagaMessage1)))
            .Throws(new Exception("Test Exception"));

        var result = await _reader.GetNext(TestData.DefaultQueueName);
        Assert.IsTrue(result is UnusableResult<QueueContext>);
        var context = result.Value;
        Assert.IsNotNull(context);
        Assert.AreSame(_getPendingResult, context.Data);
        Assert.AreEqual(TestData.DefaultQueueName, context.SourceQueue);
        Assert.IsFalse(context.SagaBlocked);
        Assert.IsNull(context.Message);
    }

    [TestMethod]
    public async Task Given_RetryStrategyReturnsFail_When_Fail_Then_ErrorHandlerIsInvoked()
    {
        var context = TestData.CreateQueueContext();

        _determineRetryResult = new(false, TimeSpan.Zero);

        var exception = new ApplicationException();

        await _reader.Fail(context, exception);
        _failures.Verify(f => f.Failed(context, context.Message, exception), Times.Once());
    }

    [TestMethod]
    public async Task Given_RetryStrategyReturnsRetry_When_Fail_Then_ErrorHandlerIsNotInvoked()
    {
        var context = TestData.CreateQueueContext();

        var exception = new ApplicationException();

        _determineRetryResult = new(true, TimeSpan.FromSeconds(5));

        await _reader.Fail(context, exception);
        _failures.Verify(f => f.Failed(context, context.Message, exception), Times.Never());
    }
    
        [TestMethod]
        public async Task Given_UnusableResultWithoutHeaders_When_FailImmediately_Then_FailureProcess()
        {
            var exception = new Exception("Test Exception");
            _context.Data.Headers = new DeserializationFailed<Headers>("Sad Face");
            var readResult = new UnusableResult<QueueContext>(exception, _context);

            var expectedId = _context.Data.Id;
            _dataAccess.Setup(d => d.FailMessage(_context.Data, _context.SourceQueue))
                .Callback((QueueData m, QueueName _) =>
                {
                    Assert.AreSame(_context.Data, m);
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.IsTrue(m.Headers.IsSuccess); // headers get replaced
                    Assert.IsNotNull(_context.Headers.ExceptionDetails);
                });

            await _reader.FailImmediately(readResult);

            _meters.Verify(c => c.FailMessage(), Times.Once);
            _dataAccess.Verify(c => c.FailMessage(It.IsAny<QueueData>(), _context.SourceQueue), Times.Once);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Never());
        }

        [TestMethod]
        public async Task Given_UnusableResultWithHeaders_When_FailImmediately_Then_FailureProcess()
        {
            var exception = new Exception("Test Exception");
            _context.Data.Headers = new Serializable<Headers>(new());
            var readResult = new UnusableResult<QueueContext>(exception, _context);

            var expectedId = _context.Data.Id;
            _dataAccess.Setup(d => d.FailMessage(_context.Data, _context.SourceQueue))
                .Callback((QueueData m, QueueName _) =>
                {
                    Assert.AreSame(_context.Data, m);
                    Assert.AreEqual(expectedId, m.Id);
                    Assert.AreSame(_context.Headers, m.Headers.Value);
                    Assert.IsNotNull(_context.Headers.ExceptionDetails);
                });

            await _reader.FailImmediately(readResult);

            _meters.Verify(c => c.FailMessage(), Times.Once);
            _dataAccess.Verify(c => c.FailMessage(It.IsAny<QueueData>(), _context.SourceQueue), Times.Once);
            _failures.Verify(f => f.Failed(_context, _context.Message, exception), Times.Never());
        }
}
