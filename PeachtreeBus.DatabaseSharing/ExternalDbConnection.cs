using System;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.DatabaseSharing;

public class ExternalDbConnectionException(string message) : SharedDatabaseException(message);

public class ExternalDbConnection(System.Data.Common.DbConnection connection)
    : IDbConnection
{
    public bool Disposed { get; private set; }

    public System.Data.Common.DbConnection Connection { get; } = connection;

    [ExcludeFromCodeCoverage(Justification = "Requires an initialized connection object.")]
    public ConnectionState State => Connection.State;

    private const string CannotBeginTransaction =
        "A transaction can not be started when an externally managed transaction has been provided.";
    private const string CannotOpen =
        "Attempt to Open an Externally Managed Connection. An Externally Managed Connection's connection state cannot be changed.";
    private const string CannotClose =
        "Attempt to Close an Externally Managed Connection. An Externally Managed Connection's connection state cannot be changed.";

    public IDbTransaction BeginTransaction() =>
        throw new ExternalDbConnectionException(CannotBeginTransaction);
    public ValueTask<IDbTransaction> BeginTransactionAsync(CancellationToken _ = default) =>
        throw new ExternalDbConnectionException(CannotBeginTransaction);
    public void Open() =>
        throw new ExternalDbConnectionException(CannotOpen);
    public Task OpenAsync(CancellationToken _ = default) =>
        throw new ExternalDbConnectionException(CannotOpen);
    public void Close() => 
        throw new ExternalDbConnectionException(CannotClose);
    public Task CloseAsync()=> 
        throw new ExternalDbConnectionException(CannotClose);

    public void Dispose()
    {
        // do not dispose the connection or transaction.
        // This object does not own it.
        Disposed = true;
        GC.SuppressFinalize(this);
    }

    public ValueTask DisposeAsync()
    {
        // do not dispose the connection or transaction.
        // This object does not own it.
        Disposed = true;
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}

