using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.DatabaseSharing;

public class ExternalDbTransactionException(string message) : SharedDatabaseException(message);

public class ExternalDbTransaction(System.Data.Common.DbTransaction transaction) : IDbTransaction
{
    public bool Disposed { get; private set; }
    public System.Data.Common.DbTransaction Transaction { get; } = transaction;

    private const string CannotCommit =
        "The transaction cannot be committed because it is an externally managed transaction.";

    private const string CannotRollback =
        "The transaction cannot be rolled back because it is an externally managed transaction.";

    public void Commit() =>
        throw new ExternalDbTransactionException(CannotCommit);

    public Task CommitAsync(CancellationToken _ = default) =>
        throw new ExternalDbTransactionException(CannotCommit);

    public void Rollback() => 
        throw new ExternalDbTransactionException(CannotRollback);
    
    public Task RollbackAsync(CancellationToken _ = default) =>
        throw new ExternalDbTransactionException(CannotRollback);

    public void Rollback(string transactionName) => 
        Transaction.Rollback(transactionName);
    
    public Task RollbackAsync(string transactionName, CancellationToken cancellationToken = default) =>
        Transaction.RollbackAsync(transactionName, cancellationToken);

    public void Save(string savePointName) => 
        Transaction.Save(savePointName);
    
    public Task SaveAsync(string savePointName, CancellationToken cancellationToken = default) => 
        Transaction.SaveAsync(savePointName, cancellationToken);

    public void Dispose()
    {
        // do not dispose the external transaction.
        // this object does not own it.
        GC.SuppressFinalize(this);
        Disposed = true;
    }

    public ValueTask DisposeAsync()
    {
        // do not dispose the external transaction.
        // this object does not own it.
        GC.SuppressFinalize(this);
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
