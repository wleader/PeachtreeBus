using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using PeachtreeBus.Telemetry;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Subscriptions;

public interface IProcessSubscribedTask : IBaseTask;

public class ProcessSubscribedTask(
    ILogger<ProcessSubscribedTask> log,
    ISystemClock clock,
    ISubscribedReader reader,
    IMeters meters,
    IBusDataAccess dataAccess,
    ISubscribedPipelineInvoker pipelineInvoker)
    : IProcessSubscribedTask
{
    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        const string savepointName = "BeforeSubscriptionHandler";

        var started = clock.UtcNow;

        // get a message.
        var result = await reader.GetNext(cancellationToken);

        // there are no messages, so we are done. Return false so the transaction will roll back,  will sleep for a while.
        if (result is NoResult<SubscribedContext>)
            return false;

        if (result is UnusableResult<SubscribedContext> unusableResult)
        {
            await reader.FailImmediately(unusableResult);
            return true;
        }

        var context = result.Value;
        using var activity = new ReceiveActivity(context, started);

        // we found a message to process.
        log.ProcessingMessage(
            context.Data.MessageId,
            context.SubscriberId);

        try
        {
            meters.StartMessage();

            // create a save point. If anything goes wrong we can roll back to here,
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
    ISubscriptionData subscriptionData)
    : IProcessSubscribedEstimator
{
    public async Task<int> EstimateDemand()
    {
        var ids = subscriptionData.CurrentSubscriberIds;
        return ids.Any()
            ? (int)await dataAccess.EstimateSubscribedPending(ids)
            : 0;
    }
}