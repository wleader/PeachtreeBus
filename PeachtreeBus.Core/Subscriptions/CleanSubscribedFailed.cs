using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Subscriptions;

public interface ICleanSubscribedFailedTracker : ITracker;

public class CleanSubscribedFailedTracker(
    ISystemClock clock,
    IBusConfiguration config)
    : IntervalRunTracker(clock)//, config.SubscriptionConfiguration?.CleanInterval)
    , ICleanSubscribedFailedTracker
{
    public override TimeSpan? Interval =>
        config.SubscriptionConfiguration?.CleanInterval;
}

public interface ICleanSubscribedFailedTask : IBaseTask;

public class CleanSubscribedFailedTask(
    IBusConfiguration configuration,
    IBusDataAccess dataAccess,
    ISystemClock clock)
    : ICleanSubscribedFailedTask
{
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        var config = configuration.SubscriptionConfiguration;
        if (config is null || config.CleanFailed == false) return false;
        var olderThan = clock.UtcNow.Subtract(config.CleanFailedAge);
        var rows = await dataAccess.CleanSubscribedFailed(olderThan, config.CleanMaxRows);
        return rows > 0;
    }
}

public interface ICleanSubscribedFailedRunner : IRunner;

public class CleanSubscribedFailedRunner(
    IBusDataAccess dataAccess,
    ILogger<CleanSubscribedFailedRunner> log,
    ICleanSubscribedFailedTask task)
    : Runner<ICleanSubscribedFailedTask>(dataAccess, log, task)
    , ICleanSubscribedFailedRunner;

public interface ICleanSubscribedFailedStarter : IStarter;

public class CleanSubscribedFailedStarter(
    ILogger<CleanSubscribedFailedStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks,
    ICleanSubscribedFailedTracker tracker,
    IScheduledTaskCounter counter,
    IAlwaysOneEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<ICleanSubscribedFailedRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , ICleanSubscribedFailedStarter;