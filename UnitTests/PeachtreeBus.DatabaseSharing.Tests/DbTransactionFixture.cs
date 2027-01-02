using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class DbTransactionFixture
{
    private readonly MockSystemDataDbConnection _internalConnection = new();
    private MockSystemDataDbTransaction _internalTransaction = null!;
    private DbTransaction _transaction = null!;
    
    [TestInitialize]
    public void TestInitialize()
    {
        _internalConnection.Reset();
        _internalTransaction =  new MockSystemDataDbTransaction(_internalConnection,  IsolationLevel.ReadCommitted);
        _transaction = new DbTransaction(_internalTransaction);
    }
    
    [TestMethod]
    public void When_Save_Then_Save()
    {
        _transaction.Save("TestSavePoint");
        _internalTransaction.Mock.Verify(x => x.Save("TestSavePoint"), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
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
    
    [TestMethod]
    public void When_Rollback_Then_Rollback()
    {
        _transaction.Rollback();
        _internalTransaction.Mock.Verify(x => x.Rollback(), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }
    
    [TestMethod]
    public async Task When_RollbackAsync_Then_RollbackAsync()
    {
        var cts = new CancellationTokenSource();
        await _transaction.RollbackAsync(cts.Token);
        _internalTransaction.Mock.Verify(x => x.RollbackAsync(cts.Token), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_Commit_Then_Commit()
    {
        _transaction.Commit();
        _internalTransaction.Mock.Verify(x => x.Commit(), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_CommitAsync_Then_CommitAsync()
    {
        var cts = new CancellationTokenSource();
        await _transaction.CommitAsync(cts.Token);
        _internalTransaction.Mock.Verify(x => x.CommitAsync(cts.Token), Times.Once);
        _internalTransaction.Mock.VerifyNoOtherCalls();
    }
    
}