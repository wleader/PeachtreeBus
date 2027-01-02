using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class ExternalDbTransactionFixture
{
    private readonly MockSystemDataDbConnection _connection = new();
    private MockSystemDataDbTransaction _internalTransaction = null!;
    private ExternalDbTransaction _transaction = null!;

    [TestInitialize]
    public void Intialize()
    {
        _connection.Reset();
        _internalTransaction = new(_connection);
        _transaction = new(_internalTransaction);
    }

    [TestMethod]
    public void When_Dispose_Then_IsDisposed()
    {
        Assert.IsFalse(_transaction.Disposed);
        _transaction.Dispose();
        Assert.IsTrue(_transaction.Disposed);
    }

    [TestMethod]
    public async Task When_DisposeAsync_Then_IsDisposed()
    {
        Assert.IsFalse(_transaction.Disposed);
        await _transaction.DisposeAsync();
        Assert.IsTrue(_transaction.Disposed);
    }

    [TestMethod]
    public void When_Commit_Then_Throws()
    {
        Assert.ThrowsExactly<ExternalDbTransactionException>(() => _transaction.Commit());
    }

    [TestMethod]
    public async Task When_CommitAsync_Then_Throws()
    {
        await Assert.ThrowsExactlyAsync<ExternalDbTransactionException>(() => _transaction.CommitAsync());
    }

    [TestMethod]
    public void When_Rollback_Then_Throws()
    {
        Assert.ThrowsExactly<ExternalDbTransactionException>(() => _transaction.Rollback());
    }

    [TestMethod]
    public async Task When_RollbackAsync_Then_Throws()
    {
        await Assert.ThrowsExactlyAsync<ExternalDbTransactionException>(() => _transaction.RollbackAsync());
    }

    [TestMethod]
    public async Task When_SaveAsync_Then_SaveAsync()
    {
        var cts = new CancellationTokenSource();
        await _transaction.SaveAsync("TestSavePoint", cts.Token);
        _internalTransaction.Mock.Verify(x => x.SaveAsync("TestSavePoint", cts.Token), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_Save_Then_Save()
    {
        _transaction.Save("TestSavePoint");
        _internalTransaction.Mock.Verify(x => x.Save("TestSavePoint"), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_RollbackToSavepoint_Then_Rollback()
    {
        _transaction.Rollback("TestRollbackPoint");
        _internalTransaction.Mock.Verify(x => x.Rollback("TestRollbackPoint"), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_RollbackToSavepointAsync_Then_Rollback()
    {
        var cts = new CancellationTokenSource();
        await _transaction.RollbackAsync("TestRollbackPoint", cts.Token);
        _internalTransaction.Mock.Verify(x => x.RollbackAsync("TestRollbackPoint", cts.Token), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }
}