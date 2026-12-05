using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class ExternalDbConnectionFixture
{
    private readonly MockSystemDataDbConnection _internalConnection = new();
    private ExternalDbConnection _connection = null!;

    [TestInitialize]
    public void Initialize()
    {
        _internalConnection.Reset();
        _connection = new(_internalConnection);
    }
    [TestMethod]
    public void When_Dispose_Then_ConnectionIsNotDisposed()
    {
        // an external connection must never allow the System Data connection to be disposed.
        _connection.Dispose();
        _internalConnection.Mock.Verify(x => x.Dispose(It.IsAny<bool>()), Times.Never);
        _internalConnection.Mock.Verify(x => x.DisposeAsync(), Times.Never);
        Assert.IsTrue(_connection.Disposed);
    }
    
        
    [TestMethod]
    public async Task When_DisposeAsync_Then_ConnectionIsNotDisposed()
    {
        // an external connection must never allow the System Data connection to be disposed.
        await _connection.DisposeAsync();
        _internalConnection.Mock.Verify(x => x.Dispose(It.IsAny<bool>()), Times.Never);
        _internalConnection.Mock.Verify(x => x.DisposeAsync(), Times.Never);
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
    public void When_Open_Then_Throws()
    {
        Assert.ThrowsExactly<ExternalDbConnectionException>(_connection.Open);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_OpenAsync_Then_Throws()
    {
        var cts = new CancellationTokenSource();
        await Assert.ThrowsExactlyAsync<ExternalDbConnectionException>(() => _connection.OpenAsync(cts.Token));
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_BeginTransaction_Then_Throws()
    {
        Assert.ThrowsExactly<ExternalDbConnectionException>(_connection.BeginTransaction);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task When_BeginTransactionAsync_Then_Throws()
    {
        var cts = new CancellationTokenSource();
        await Assert.ThrowsExactlyAsync<ExternalDbConnectionException>(() =>
            _connection.BeginTransactionAsync(cts.Token).AsTask());
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void When_Close_Then_Throws()
    {
        Assert.ThrowsExactly<ExternalDbConnectionException>(_connection.Close);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Task_When_CloseAsync_Then_Throws()
    {
        await Assert.ThrowsExactlyAsync<ExternalDbConnectionException>(_connection.CloseAsync);
        _internalConnection.Mock.VerifyNoOtherCalls();
    }
}