using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Queues;

public interface ICleanQueuedCompletedTracker : ITracker;

public class CleanQueuedCompletedTracker(
    ISystemClock clock,
    IBusConfiguration config)
    : IntervalRunTracker(clock)
    , ICleanQueuedCompletedTracker
{
    public override TimeSpan? Interval =>
        config.QueueConfiguration?.CleanInterval;
}

public interface ICleanQueuedCompletedTask : IBaseTask;

public class CleanQueuedCompletedTask(
    IBusConfiguration configuration,
    IBusDataAccess dataAccess,
    ISystemClock clock)
    : ICleanQueuedCompletedTask
{
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        var config = configuration.QueueConfiguration;
        if (config is null || !config.CleanCompleted) return false;
        var olderThan = clock.UtcNow.Subtract(config.CleanCompleteAge);
        var rows = await dataAccess.CleanQueueCompleted(config.QueueName, olderThan, config.CleanMaxRows);
        return rows != 0;
    }
}

public interface ICleanQueuedCompletedRunner : IRunner;

public class CleanQueuedCompletedRunner(
    IBusDataAccess dataAccess,
    ILogger<CleanQueuedCompletedRunner> log,
    ICleanQueuedCompletedTask task)
    : Runner<ICleanQueuedCompletedTask>(dataAccess, log, task)
    , ICleanQueuedCompletedRunner;


public interface ICleanQueuedCompletedStarter : IStarter;

public class CleanQueuedCompletedStarter(
    ILogger<CleanQueuedCompletedStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks,
    ICleanQueuedCompletedTracker tracker,
    IScheduledTaskCounter counter,
    IAlwaysOneEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<ICleanQueuedCompletedRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , ICleanQueuedCompletedStarter;