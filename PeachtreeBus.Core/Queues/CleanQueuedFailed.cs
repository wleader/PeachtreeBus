using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Queues;

public interface ICleanQueuedFailedTracker : ITracker;

public class CleanQueuedFailedTracker(
    ISystemClock clock,
    IBusConfiguration config)
    : IntervalRunTracker(clock)
    , ICleanQueuedFailedTracker
{
    public override TimeSpan? Interval =>
        config.QueueConfiguration?.CleanInterval;
}

public interface ICleanQueuedFailedTask : IBaseTask;

public class CleanQueuedFailedTask(
    IBusConfiguration configuration,
    IBusDataAccess dataAccess,
    ISystemClock clock)
    : ICleanQueuedFailedTask
{
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        var config = configuration.QueueConfiguration;
        if (config is null || !config.CleanFailed) return false;
        var olderThan = clock.UtcNow.Subtract(config.CleanFailedAge);
        var rows = await dataAccess.CleanQueueFailed(config.QueueName, olderThan, config.CleanMaxRows);
        return rows != 0;
    }
}

public interface ICleanQueuedFailedRunner : IRunner;

public class CleanQueuedFailedRunner(
    IBusDataAccess dataAccess,
    ILogger<CleanQueuedFailedRunner> log,
    ICleanQueuedFailedTask task)
    : Runner<ICleanQueuedFailedTask>(dataAccess, log, task)
    , ICleanQueuedFailedRunner;

public interface ICleanQueuedFailedStarter : IStarter;

public class CleanQueuedFailedStarter(
    ILogger<CleanQueuedFailedStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks,
    ICleanQueuedFailedTracker tracker,
    IScheduledTaskCounter counter,
    IAlwaysOneEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<ICleanQueuedFailedRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , ICleanQueuedFailedStarter;
