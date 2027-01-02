using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

public interface IMockSystemDataDbTransaction
{
    System.Data.Common.DbConnection? DbConnection { get; }
    IsolationLevel IsolationLevel { get; }
    void Save(string savepointName);
    Task SaveAsync(string savepointName, CancellationToken cancellationToken = default);
    void Commit();
    Task CommitAsync(CancellationToken cancellationToken = default);
    void Rollback();
    Task RollbackAsync(CancellationToken cancellationToken = default);
    void Rollback(string savepointName);
    Task RollbackAsync(string savepointName, CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage(Justification = "Not deliverable code or a test.")]
public class MockSystemDataDbTransaction : System.Data.Common.DbTransaction
{
    public Mock<IMockSystemDataDbTransaction> Mock { get; } = new();

    public MockSystemDataDbTransaction(
        MockSystemDataDbConnection systemDataDbConnection,
        IsolationLevel isolationLevel = IsolationLevel.Unspecified)
    {
        Mock.Reset();
        Mock.SetupGet(x => x.DbConnection).Returns(() => systemDataDbConnection);
        Mock.SetupGet(x => x.IsolationLevel).Returns(() => isolationLevel);
    }

    public override void Commit() => Mock.Object.Commit();
    public override Task CommitAsync(CancellationToken cancellationToken = default) =>
        Mock.Object.CommitAsync(cancellationToken);
    public override void Rollback() => Mock.Object.Rollback();
    public override Task RollbackAsync(CancellationToken cancellationToken = default) =>
        Mock.Object.RollbackAsync(cancellationToken);
    protected override System.Data.Common.DbConnection? DbConnection => Mock.Object.DbConnection;
    public override IsolationLevel IsolationLevel => Mock.Object.IsolationLevel;
    public override void Save(string savepointName) => Mock.Object.Save(savepointName);
    public override void Rollback(string savepointName) => Mock.Object.Rollback(savepointName);
    public override Task SaveAsync(string savepointName, CancellationToken cancellationToken = default) =>
        Mock.Object.SaveAsync(savepointName, cancellationToken);
    public override Task RollbackAsync(string savepointName, CancellationToken cancellationToken = default) =>
        Mock.Object.RollbackAsync(savepointName, cancellationToken);
}