using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.DatabaseSharing;

public interface IDbConnection : IDisposable, IAsyncDisposable
{
    bool Disposed { get; }
    System.Data.Common.DbConnection Connection { get; }
    System.Data.ConnectionState State { get; }
    void Open();
    Task OpenAsync(CancellationToken cancellationToken = default);
    IDbTransaction BeginTransaction();
    ValueTask<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    void Close();
    Task CloseAsync();
}

public class DbConnection(System.Data.Common.DbConnection connection)
    : BaseDisposable<System.Data.Common.DbConnection>(connection)
    , IDbConnection
{
    public System.Data.Common.DbConnection Connection { get; } = connection;
    public System.Data.ConnectionState State => Connection.State; 
    public void Open() => Connection.Open();
    public Task OpenAsync(CancellationToken cancellationToken = default) => Connection.OpenAsync(cancellationToken);
    public void Close() => Connection.Close();
    public Task CloseAsync() => Connection.CloseAsync();
    public IDbTransaction BeginTransaction() => new DbTransaction(Connection.BeginTransaction());
    public async ValueTask<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => 
        new DbTransaction(await Connection.BeginTransactionAsync(cancellationToken));
}