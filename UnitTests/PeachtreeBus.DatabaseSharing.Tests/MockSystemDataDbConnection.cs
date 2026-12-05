using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

public interface IMockSystemDataDbConnection
{
    System.Data.Common.DbTransaction BeginDbTransaction(IsolationLevel isolationLevel);

    ValueTask<System.Data.Common.DbTransaction> BeginDbTransactionAsync(IsolationLevel isolationLevel,
        CancellationToken cancellationToken);

    void ChangeDatabase(string databaseName);
    void Open();
    Task OpenAsync(CancellationToken cancellationToken);
    void Close();
    Task CloseAsync();
    ValueTask DisposeAsync();
    void Dispose(bool disposing);
    ConnectionState State { get; }
}

[ExcludeFromCodeCoverage(Justification = "Not deliverable code or a test.")]
public class MockSystemDataDbConnection : System.Data.Common.DbConnection
{
    public Mock<IMockSystemDataDbConnection> Mock { get; } = new();

    public MockSystemDataDbConnection() => Reset();

    public void Reset()
    {
        Mock.Reset();

        Mock.Setup(x => x.BeginDbTransaction(It.IsAny<IsolationLevel>()))
            .Returns((IsolationLevel isolationLevel) => new MockSystemDataDbTransaction(this, isolationLevel));

        Mock.Setup(x => x
                .BeginDbTransactionAsync(It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IsolationLevel isolationLevel, CancellationToken cancellationToken) =>
                new MockSystemDataDbTransaction(this, isolationLevel));

        Mock.SetupGet(x => x.State).Returns(ConnectionState.Closed);
    }

    protected override System.Data.Common.DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        Mock.Object.BeginDbTransaction(isolationLevel);

    protected override ValueTask<System.Data.Common.DbTransaction> BeginDbTransactionAsync(
        IsolationLevel isolationLevel, CancellationToken cancellationToken) => 
            Mock.Object.BeginDbTransactionAsync(isolationLevel, cancellationToken);
    
    public override void ChangeDatabase(string databaseName) =>
        Mock.Object.ChangeDatabase(databaseName);

    public override void Close() => Mock.Object.Close();

    public override void Open() => Mock.Object.Open();

    public override Task OpenAsync(CancellationToken cancellationToken) => Mock.Object.OpenAsync(cancellationToken);

    public override Task CloseAsync() => Mock.Object.CloseAsync();

    [AllowNull] public override string ConnectionString { get; set; }
    public override string Database { get; } = "MockDatabase";
    public override ConnectionState State => Mock.Object.State;
    public override string DataSource { get; } = "MockDataSource";
    public override string ServerVersion { get; } = "MockServerVersion";

    protected override DbCommand CreateDbCommand()
    {
        throw new System.NotImplementedException();
    }

    public override ValueTask DisposeAsync() => Mock.Object.DisposeAsync();

    protected override void Dispose(bool disposing) => Mock.Object.Dispose(disposing);
}