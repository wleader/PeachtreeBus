using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Core.Tests.Fakes;
using PeachtreeBus.Core.Tests.Telemetry;
using PeachtreeBus.Data;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Telemetry;
using PeachtreeBus.Testing;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Subscriptions;

[TestClass]
public class ProcessSubscribedTaskFixture
{
    private ProcessSubscribedTask _task = null!;
    private readonly Mock<IBusDataAccess> _dataAccess = new();
    private readonly Mock<IMeters> _meters = new();
    private readonly Mock<ISubscribedPipelineInvoker> _invoker = new();
    private readonly Mock<ISubscribedReader> _reader = new();
    private readonly MockSystemClock _clock = new();

    private SubscribedContext _context = null!;

    private bool _savepointCreated;
    private bool _pipelineInvoked;

    [TestInitialize]
    public void Initialize()
    {
        _reader.Reset();
        _invoker.Reset();
        _meters.Reset();
        _dataAccess.Reset();
        _clock.Reset();

        _savepointCreated = false;
        _pipelineInvoked = false;

        _dataAccess.Setup(d => d.CreateSavepoint("BeforeSubscriptionHandler"))
            .Callback((string _) => _savepointCreated = true);

        _invoker.Setup(i => i.Invoke(It.IsAny<SubscribedContext>()))
            .Callback((SubscribedContext c) =>
            {
                Assert.AreSame(_context, c);
                Assert.IsTrue(_savepointCreated, "Savepoint was not created before invoking the pipeline.");
                _pipelineInvoked = true;
            });

        _dataAccess.DisallowTransactions();
        _context = TestData.CreateSubscribedContext();
        _reader.Setup(r => r.GetNext())
            .ReturnsAsync(() => _context);
        _reader.Setup(r => r.Complete(_context))
            .Callback(() =>
            {
                Assert.IsTrue(_pipelineInvoked, "Message completed without invoking pipeline.");
            });

        _task = new(
            FakeLog.Create<ProcessSubscribedTask>(),
            _clock.Object,
            _reader.Object,
            _meters.Object,
            _dataAccess.Object,
            _invoker.Object);
    }


    [TestCleanup]
    public void TestCleanup()
    {
        _dataAccess.Verify();
    }

    [TestMethod]
    public async Task Given_NoPendingMessages_When_DoWork_Then_ReturnFalse()
    {
        _reader.Setup(r => r.GetNext())
            .ReturnsAsync(new NoResult<SubscribedContext>());
        Assert.IsFalse(await _task.RunOne());
    }

    [TestMethod]
    public async Task Given_UnusableMessage_When_DoWork_Then_FailImmediately_And_ReturnFalse()
    {
        var unusable = new UnusableResult<SubscribedContext>("unusable", _context);
        _reader.Setup(r => r.GetNext())
            .ReturnsAsync(unusable);
        Assert.IsTrue(await _task.RunOne());
        _reader.Verify(r => r.FailImmediately(unusable), Times.Once);
        _dataAccess.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Given_AMessage_When_DoWork_Then_IncrementCounters()
    {
        Assert.IsTrue(await _task.RunOne());
        _meters.Verify(c => c.StartMessage(), Times.Once);
        _meters.Verify(c => c.FinishMessage(), Times.Once);
    }

    [TestMethod]
    public async Task Given_AMessage_When_DoWork_Then_Activity()
    {
        using var listener = new TestActivityListener(ActivitySources.Messaging);
        Assert.IsTrue(await _task.RunOne());
        var activity = listener.ExpectOneCompleteActivity();
        ReceiveActivityFixture.AssertActivity(activity, _context, _clock.UtcNow);
    }

    [TestMethod]
    public async Task Given_AMessage_When_DoWork_Then_CreatesSavepoint_And_InvokesPipeline_And_Completes()
    {
        Assert.IsTrue(await _task.RunOne());
        _reader.Verify(r => r.GetNext(), Times.Once);
        _dataAccess.Verify(d => d.CreateSavepoint("BeforeSubscriptionHandler"), Times.Once);
        _invoker.Verify(d => d.Invoke(_context), Times.Once);
        _reader.Verify(r => r.Complete(_context), Times.Once);
    }

    [TestMethod]
    public async Task Given_PipelineThrows_When_DoWork_Then_RollsBackToSavepoint_And_ActivityHasException_And_MessageFails()
    {
        var ex = new TestException();
        _invoker.Setup(i => i.Invoke(_context))
            .ThrowsAsync(ex);
        using var listener = new TestActivityListener(ActivitySources.Messaging);

        Assert.IsTrue(await _task.RunOne());
        _reader.Verify(r => r.GetNext(), Times.Once);
        _dataAccess.Verify(d => d.CreateSavepoint("BeforeSubscriptionHandler"), Times.Once);
        _invoker.Verify(d => d.Invoke(_context), Times.Once);
        _dataAccess.Verify(d => d.RollbackToSavepoint("BeforeSubscriptionHandler"), Times.Once);
        _reader.Verify(r => r.Fail(_context, ex), Times.Once);

        var activity = listener.ExpectOneCompleteActivity();
        activity.AssertException(ex);
    }

    [TestMethod]
    public async Task Given_PipelineThrows_And_RollbackThrows_When_DoWork_Then_ThrowsAggregateException()
    {
        var ex = new TestException();
        _invoker.Setup(i => i.Invoke(_context))
            .Callback(() => _pipelineInvoked = true)
            .ThrowsAsync(ex);

        var rollbackException = new InvalidOperationException("Rollback Failed.");
        _dataAccess.Setup(x => x.RollbackToSavepoint("BeforeSubscriptionHandler"))
            .Throws(rollbackException);

        var thrown = await Assert.ThrowsExactlyAsync<AggregateException>(() => _task.RunOne(CancellationToken.None));
        CollectionAssert.Contains(thrown.InnerExceptions, ex);
        CollectionAssert.Contains(thrown.InnerExceptions, rollbackException);
    }
}
