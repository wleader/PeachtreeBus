using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using PeachtreeBus.Tasks;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Queues;

public interface IProcessQueuedTask : IBaseTask;

public class ProcessQueuedTask(
    IBusConfiguration configuration,
    ISystemClock clock,
    ILogger<ProcessQueuedTask> log,
    IQueueReader queueReader,
    IMeters meters,
    IBusDataAccess dataAccess,
    IQueuePipelineInvoker pipelineInvoker)
    : IProcessQueuedTask
{
    private const string SavepointName = "BeforeMessageHandler";

    public async Task<bool> RunOne(CancellationToken cancellationToken = default)
    {
        var queueConfig = configuration.QueueConfiguration;

        if (queueConfig is null) return false;

        // make a note of when we started, so that we can back-date the activity
        // if we found a message to process.
        var started = clock.UtcNow;

        // get a message.
        var result = await queueReader.GetNext(queueConfig.QueueName, cancellationToken);

        // if no messages, roll back the transaction, and end the task runner.
        if (result is NoResult<QueueContext>)
            return false;

        if (result is UnusableResult<QueueContext> unusableResult)
        {
            await queueReader.FailImmediately(unusableResult);
            return true;
        }

        var context = result.Value;
        // we got a message, generate an activity.
        using var activity = new ReceiveActivity(context, started);

        // we found a message to process.
        log.ProcessingMessage(context.MessageId, context.MessageClass);

        try
        {
            meters.StartMessage();

            // create a save point. If anything goes wrong we can roll back to here,
            // increment the retry count and try again later.
            dataAccess.CreateSavepoint(SavepointName);

            await pipelineInvoker.Invoke(context);

            if (context.SagaBlocked)
            {
                // the saga is blocked. delay the message and try again later.
                log.SagaBlocked(context.CurrentHandler!, context.SagaKey);
                dataAccess.RollbackToSavepoint(SavepointName);
                await queueReader.DelayMessage(context, 250);
                meters.SagaBlocked();
                return true;
            }

            // if nothing threw an exception, we can mark the message as processed.
            await queueReader.Complete(context);
        }
        catch (Exception ex)
        {
            // there was an exception, Rollback to the save point to undo
            // any db changes done by the handlers.
            log.HandlerException(context.CurrentHandler!, context.MessageId, context.MessageClass, ex);
            activity.AddException(ex);

            dataAccess.RollbackToSavePointAfterException(SavepointName, ex);
            // increment the retry count, (or maybe even fail the message)
            await queueReader.Fail(context, ex);
        }
        finally
        {
            meters.FinishMessage();
        }
        return true;
    }
}

public interface IProcessQueuedRunner : IRunner;

public class ProcessQueuedRunner(
    IBusDataAccess dataAccess,
    ILogger<ProcessQueuedRunner> log,
    IProcessQueuedTask task)
    : Runner<IProcessQueuedTask>(dataAccess, log, task)
    , IProcessQueuedRunner;


public interface IProcessQueuedStarter : IStarter;

public class ProcessQueuedStarter(
    ILogger<ProcessQueuedStarter> log,
    IScopeFactory scopeFactory,
    ICurrentTasks tasks,
    IAlwaysRunTracker tracker,
    IMessagingTaskCounter counter,
    IProcessQueuedEstimator estimator,
    IBusDataAccess dataAccess)
    : Starter<IProcessQueuedRunner>(log, scopeFactory, tasks, tracker, counter, estimator, dataAccess)
    , IProcessQueuedStarter;

public interface IProcessQueuedEstimator : IEstimator;

public class ProcessQueuedEstimator(
    IBusDataAccess dataAccess,
    IBusConfiguration busConfiguration)
    : IProcessQueuedEstimator
{
    public async Task<int> EstimateDemand()
    {
        var c = busConfiguration.QueueConfiguration;
        return c is null
            ? 0
            : (int)await dataAccess.EstimateQueuePending(c.QueueName);
    }
}
