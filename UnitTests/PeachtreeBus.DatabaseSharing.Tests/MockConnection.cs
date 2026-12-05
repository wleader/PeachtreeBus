using System.Data;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

public class MockConnection
{
    public Mock<IDbConnection> Mock { get; } = new();
    public IDbConnection Object => Mock.Object;
    public MockConnection() => Reset();
    public MockTransaction? CurrentTransaction { get; private set; }

    private readonly Mock<System.Data.Common.DbConnection> _connection = new();
    private ConnectionState _connectionState = ConnectionState.Closed;

    public void Reset()
    {
        Mock.Reset();

        Mock.SetupGet(x => x.State)
            .Returns(() => _connectionState);
        Mock.SetupGet(x => x.Connection)
            .Returns(() => _connection.Object);

        Mock.Setup(x => x.Open())
            .Callback(() => _connectionState = ConnectionState.Open);

        Mock.Setup(x => x.BeginTransaction())
            .Returns(() =>
            {
                CurrentTransaction = new();
                return CurrentTransaction.Object;
            });
    }

    public void Then_WasDisposed(bool disposed = true) =>
        Mock.Verify(x => x.Dispose(),
            Times.Exactly(disposed ? 1 : 0));
    
    public void Then_WasDisposedAsync(bool disposed = true) =>
        Mock.Verify(x => x.DisposeAsync(),
            Times.Exactly(disposed ? 1 : 0));

    public void Then_ConnectionWasOpened() =>
        Mock.Verify(x => x.Open(), Times.Once);
}