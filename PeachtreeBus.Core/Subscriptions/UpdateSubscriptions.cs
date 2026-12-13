using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Subscriptions;

public interface IUpdateSubscriptionsTracker : ITracker;

public class UpdateSubscriptionsTracker(
    ISystemClock clock,
    IBusConfiguration config)
    : IntervalRunTracker(clock)
    , IUpdateSubscriptionsTracker
{
    // divide by two so that we update the subscriptions well
    // before they expire.
    public override TimeSpan? Interval =>
        config.SubscriptionConfiguration is null
            ? null
            : config.SubscriptionConfiguration.Lifespan / 2;
}

public interface IUpdateSubscriptionsTask : IBaseTask;

public class UpdateSubscriptionsTask(
    IBusDataAccess dataAccess,
    IBusConfiguration configuration,
    ISystemClock clock)
    : IUpdateSubscriptionsTask
{
    private bool _taskComplete;
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        var config = configuration.SubscriptionConfiguration;
        if (_taskComplete || config is null) return false;
        var until = clock.UtcNow.Add(config.Lifespan);
        foreach (var subscription in config.Subscriptions)
        {
            await dataAccess.Subscribe(
                subscription.SubscriberId,
                subscription.Topic,
                until);
        }
        _taskComplete = true;
        return true;
    }
}

public interface IUpdateSubscriptionsRunner : IRunner;

public class UpdateSubscriptionsRunner(
    IBusDataAccess dataAccess,
    ILogger<UpdateSubscriptionsRunner> log,
    IUpdateSubscriptionsTask task)
    : Runner<IUpdateSubscriptionsTask>(dataAccess, log, task)
    , IUpdateSubscriptionsRunner;

public interface IUpdateSubscriptionsStarter : IStarter;

public class UpdateSubscriptionsStarter(
    ILogger<UpdateSubscriptionsStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks, 
    IUpdateSubscriptionsTracker tracker,
    IScheduledTaskCounter counter,
    IAlwaysOneEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<IUpdateSubscriptionsRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , IUpdateSubscriptionsStarter;