using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Core.Tests.Fakes;
using PeachtreeBus.Data;
using PeachtreeBus.Subscriptions;
using PeachtreeBus.Testing;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Subscriptions;


[TestClass]
public class CleanSubscribedCompletedTaskFixture
{
    private CleanSubscribedCompletedTask _task = null!;
    private readonly Mock<IBusConfiguration> _busConfiguration = new();
    private readonly Mock<IBusDataAccess> _dataAccess = new();
    private readonly MockSystemClock _clock = new();

    [TestInitialize]
    public void Initialize()
    {
        _busConfiguration.Reset();
        _dataAccess.Reset();
        _clock.Reset();

        _task = new(
            _busConfiguration.Object,
            _dataAccess.Object,
            _clock.Object);
    }

    [TestMethod]
    public async Task Given_NoConfiguration_When_Run_Then_False()
    {
        _busConfiguration.Given_NoSubscriptionConfiguration();
        Assert.IsFalse(await _task.RunOne(CancellationToken.None));
    }

    [TestMethod]
    public async Task Given_CleanCompletedFalse_When_Run_Then_ReturnsFalse_and_DataAccessNotInvoked()
    {
        var queueConfig = _busConfiguration.Given_SubscriptionConfiguration();
        queueConfig.CleanCompleted = false;

        Assert.IsFalse(await _task.RunOne(CancellationToken.None));
        _dataAccess.Verify(d => d.CleanSubscribedCompleted(
            It.IsAny<UtcDateTime>(),
            It.IsAny<int>()), Times.Never);
        _dataAccess.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(1, true)]
    [DataRow(100, true)]
    [DataRow(1000, true)]
    public async Task Given_Configuration_And_RowsCleaned_When_Run_Then_Result(int rowsCleaned, bool expectedResult)
    {
        var c = _busConfiguration.Given_SubscriptionConfiguration();
        Assert.AreNotEqual(c.CleanCompleteAge, c.CleanFailedAge);

        _dataAccess.Setup(d => d.CleanSubscribedCompleted(
            It.IsAny<UtcDateTime>(), It.IsAny<int>()))
            .ReturnsAsync(() => rowsCleaned);
        Assert.AreEqual(expectedResult, await _task.RunOne(CancellationToken.None));
        var expectedOlderThan = _clock.UtcNow.Subtract(c.CleanCompleteAge);
        var expectedMaxRows = c.CleanMaxRows;
        _dataAccess.Verify(d => d.CleanSubscribedCompleted(expectedOlderThan, expectedMaxRows), Times.Once);
    }
}