using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class DbConnectionFixture
{
    private readonly MockSystemDataDbConnection _internalConnection = new();
    private DbConnection _connection = null!;
    
    [TestInitialize]
    public void TestInitialize()
    {
        _internalConnection.Reset();
        _connection = new(_internalConnection);
    }
    
    [TestMethod]
    public void When_Dispose_Then_Disposed()
    {
        _connection.Dispose();
        _internalConnection.Mock.Verify(x => x.Dispose(It.IsAny<bool>()), Times.Once);
        Assert.IsTrue(_connection.Disposed);
    }
    
    [TestMethod]
    public async Task When_DisposeAsync_Then_DisposeAsync()
    {
        await _connection.DisposeAsync();
        _internalConnection.Mock.Verify(x => x.DisposeAsync(), Times.Once);
        Assert.IsTrue(_connection.Disposed);
    }

    [TestMethod]
    public void When_GetConnection_Then_Connection()
    {
        Assert.AreSame(_internalConnection, _connection.Connection);
    }

    [TestMethod]
    public void When_GetState_Then_GetState()
    {
        Assert.AreEqual(ConnectionState.Closed, _connection.State);
        _internalConnection.Mock.VerifyGet(x => x.State);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_Open_Then_Open()
    {
        _connection.Open();
        _internalConnection.Mock.Verify(x => x.Open(), Times.Once);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_OpenAsync_Then_OpenAsync()
    {
        var cts = new CancellationTokenSource();
        await _connection.OpenAsync(cts.Token);
        _internalConnection.Mock.Verify(x => x.OpenAsync(cts.Token), Times.Once);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_BeginTransaction_Then_BeginTransaction()
    {
        var t = _connection.BeginTransaction();
        var internalTransaction = t.Transaction as MockSystemDataDbTransaction;
        Assert.IsNotNull(internalTransaction);
        _internalConnection.Mock.Verify(x => x.BeginDbTransaction(IsolationLevel.Unspecified), Times.Once);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_BeginTransactionAsync_Then_BeginTransactionAsync()
    {
        var cts = new CancellationTokenSource();
        var t = await _connection.BeginTransactionAsync(cts.Token);
        var internalTransaction = t.Transaction as MockSystemDataDbTransaction;
        Assert.IsNotNull(internalTransaction);
        _internalConnection.Mock.Verify(x => x
            .BeginDbTransactionAsync(IsolationLevel.Unspecified, cts.Token), Times.Once);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_Close_Then_Close()
    {
        _connection.Close();
        _internalConnection.Mock.Verify(x => x.Close(), Times.Once);
    }

    [TestMethod]
    public async Task Task_When_CloseAsync_Then_CloseAsync()
    {
        await _connection.CloseAsync();
        _internalConnection.Mock.Verify(x => x.CloseAsync(), Times.Once);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }
}