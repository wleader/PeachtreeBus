using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Errors;
using PeachtreeBus.Queues;
using PeachtreeBus.Subscriptions;
using System;

namespace PeachtreeBus.Core.Tests.Errors;

public abstract class DefaultRetryStrategyFixture<TContext, TStrategy>
    where TContext : IIncomingContext
    where TStrategy : DefaultRetryStrategy<TContext>, new()
{
    private TContext _context = default!;
    private TStrategy _testSubject = null!;

    private static readonly ApplicationException exception = new();

    [TestInitialize]
    public void Initialize()
    {
        _context = CreateContext();
        _testSubject = new();
    }
    protected abstract TContext CreateContext();

    /// <summary>
    /// Interesting note, a negative would result in a not-before in the past
    /// making for an immediate retry. Anyway its just supposed to be a basic
    /// retry system. Users that need something more sophisticated could make their own.
    /// </summary>
    [TestMethod]
    [DataRow(5, 1, true, 5)]
    [DataRow(5, 2, true, 10)]
    [DataRow(5, 3, true, 15)]
    [DataRow(5, 4, true, 20)]
    [DataRow(5, 5, false, 25)]
    [DataRow(5, 6, false, 30)]
    [DataRow(6, 5, true, 25)]
    public void Given_FailureCount_When_Determine_Then_RetryAndDelay(
        int maxRetries, int failureCount, bool expectRetry, int delaySeconds)
    {
        _testSubject.MaxRetries = maxRetries;
        Assert.AreEqual(maxRetries, _testSubject.MaxRetries);

        var result = _testSubject.DetermineRetry(_context, exception, new(failureCount));
        Assert.AreEqual(expectRetry, result.ShouldRetry);
        Assert.AreEqual(delaySeconds, result.Delay.TotalSeconds);
    }
}

[TestClass]
public class DefaultQueueRetryStrategyFixture
    : DefaultRetryStrategyFixture<IQueueContext, DefaultQueueRetryStrategy>
{
    protected override IQueueContext CreateContext() => TestData.CreateQueueContext();
}

[TestClass]
public class DefaultSubscribedRetryStrategyFixture
    : DefaultRetryStrategyFixture<ISubscribedContext, DefaultSubscribedRetryStrategy>
{
    protected override ISubscribedContext CreateContext() => TestData.CreateSubscribedContext();
}
