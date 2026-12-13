using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Exceptions;
using PeachtreeBus.Tasks;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Subscriptions;

public interface IProcessSubscribedTask : IBaseTask;

public class ProcessSubscribedTask(
    ILogger<ProcessSubscribedTask> log,
    ISystemClock clock,
    ISubscribedReader reader,
    IBusConfiguration configuration,
    IMeters meters,
    IBusDataAccess dataAccess,
    ISubscribedPipelineInvoker pipelineInvoker)
    : IProcessSubscribedTask
{
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        // if this throws, it's because the tracker
        // returned true to ShouldStart when it shouldn't have.
        var sConfig = UnreachableException.ThrowIfNull(configuration.SubscriptionConfiguration);

        const string savepointName = "BeforeSubscriptionHandler";

        var started = clock.UtcNow;

        // get a message.
        var context = await reader.GetNext(sConfig.SubscriberId, cancellationToken);

        // there are no messages, so we are done. Return false so the transaction will roll back,  will sleep for a while.
        if (context == null)
            return false;

        using var activity = new ReceiveActivity(context, started);

        // we found a message to process.
        log.ProcessingMessage(
            context.Data.MessageId,
            context.SubscriberId);

        try
        {
            meters.StartMessage();

            // creat a save point. If anything goes wrong we can roll back to here,
            // increment the retry count and try again later.
            dataAccess.CreateSavepoint(savepointName);

            await pipelineInvoker.Invoke(context);

            // if nothing threw an exception, we can mark the message as processed.
            await reader.Complete(context);
        }
        catch (Exception ex)
        {
            // there was an exception, Rollback to the save point to undo
            // any db changes done by the handlers.
            log.MessageHandlerException(
                context.Data.MessageId,
                context.SubscriberId,
                ex);
            activity.AddException(ex);

            dataAccess.RollbackToSavePointAfterException(savepointName, ex);
            // increment the retry count, (or maybe even fail the message)
            await reader.Fail(context, ex);
        }
        finally
        {
            meters.FinishMessage();
        }
        return true;
    }
}

public interface IProcessSubscribedRunner : IRunner;

public class ProcessSubscribedRunner(
    IBusDataAccess dataAccess,
    ILogger<ProcessSubscribedRunner> log,
    IProcessSubscribedTask task)
    : Runner<IProcessSubscribedTask>(dataAccess, log, task)
    , IProcessSubscribedRunner;

public interface IProcessSubscribedStarter : IStarter;

public class ProcessSubscribedStarter(
    ILogger<ProcessSubscribedStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks,
    IAlwaysRunTracker tracker,
    IMessagingTaskCounter counter,
    IProcessSubscribedEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<IProcessSubscribedRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , IProcessSubscribedStarter;
public interface IProcessSubscribedEstimator : IEstimator;

public class ProcessSubscribedEstimator(
    IBusDataAccess dataAccess,
    IBusConfiguration busConfiguration)
    : IProcessSubscribedEstimator
{
    public async Task<int> EstimateDemand()
    {
        var c = busConfiguration.SubscriptionConfiguration;
        return c is null
            ? 0
            : (int)await dataAccess.EstimateSubscribedPending(c.SubscriberId);
    }
}