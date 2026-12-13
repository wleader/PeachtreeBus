using Microsoft.Extensions.Logging;
using PeachtreeBus.Data;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Tasks;

public interface IRunner
{
    Task RunRepeatedly(CancellationToken token);
}

public abstract class Runner<TBaseTask>(
    IBusDataAccess dataAccess,
    ILogger<Runner<TBaseTask>> log,
    TBaseTask task)
    where TBaseTask : IBaseTask
{
    private readonly TBaseTask _task = task;

    public async Task RunRepeatedly(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                // while reconnecting sounds expensive, its actually not.
                // the SqlClient library code does connection pooling for us.
                dataAccess.Reconnect();
                dataAccess.BeginTransaction();
                var result = await _task.RunOne(token);

                if (result)
                {
                    dataAccess.CommitTransaction();
                }
                else
                {
                    dataAccess.RollbackTransaction();
                    break;
                }
            }
            catch (Exception e)
            {
                log.TaskException(e);
                try
                {
                    dataAccess.RollbackTransactionAfterException(e);
                }
                catch (Exception rollbackEx)
                {
                    log.RollbackFailed(rollbackEx);
                }
                break;
            }
        }
    }
}
