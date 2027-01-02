using PeachtreeBus.Errors;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Core.Tests.Fakes;

/// <summary>
/// A Circuit Breaker that never goes armed or faulted.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Fake to support testing")]
public class NullBreaker : ICircuitBreaker
{
    public CircuitBreakerConfiguration Configuration { get; } = new()
    {
        ArmedDelay = TimeSpan.Zero,
        FaultedDelay = TimeSpan.Zero,
        FriendlyName = "NullBreaker",
        TimeToFaulted = TimeSpan.MaxValue,
    };
    
    public CircuitBreakerState State => CircuitBreakerState.Clear;
    public Task Guard(Func<CancellationToken, Task> asyncAction, CancellationToken cancellationToken) => asyncAction.Invoke(cancellationToken);
    public Task<T> Guard<T>(Func<CancellationToken, Task<T>> asyncFunction, CancellationToken cancellationToken) => asyncFunction.Invoke(cancellationToken);
    public Task Guard(Func<Task> asyncAction) => asyncAction.Invoke();
    public Task<T> Guard<T>(Func<Task<T>> asyncFunction) => asyncFunction.Invoke();
    public void Guard(Action action) => action.Invoke();
}

public class FakeBreakerProvider : ICircuitBreakerProvider
{
    private readonly NullBreaker _breaker = new();

    public BreakerKey BusDataConnectionKey => new();

    public ICircuitBreaker GetBreaker(BreakerKey breakerKey) => _breaker;
}
