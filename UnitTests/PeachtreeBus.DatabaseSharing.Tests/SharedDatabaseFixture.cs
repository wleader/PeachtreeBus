using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Moq;
using Moq.Language.Flow;

namespace PeachtreeBus.DatabaseSharing.Tests;

[TestClass]
public class SharedDatabaseFixture
{
    // Moq requires this to be public.
    // ReSharper disable once MemberCanBePrivate.Global
    public interface ITransactionEvents
    {
        void Start(object? sender, EventArgs e);
        void Consume(object? sender, EventArgs e);
    }

    private readonly Mock<ITransactionEvents> _transactionEvents = new();
    private readonly MockConnectionFactory _connectionFactory = new();
    private SharedDatabase _sharedDatabase = null!;

    private MockConnection LastConnection => _connectionFactory.Connections.Last();

    [TestInitialize]
    public void Initialize()
    {
        _transactionEvents.Reset();
        _connectionFactory.Reset();

        _sharedDatabase = new(_connectionFactory);

        _sharedDatabase.TransactionConsumed += _transactionEvents.Object.Consume;
        _sharedDatabase.TransactionStarted += _transactionEvents.Object.Start;
    }

    [TestCleanup]
    public void Cleanup()
    {
        _sharedDatabase.TransactionConsumed -= _transactionEvents.Object.Consume;
        _sharedDatabase.TransactionStarted -= _transactionEvents.Object.Start;
    }

    [TestMethod]
    public void When_New_Then_HasInstanceId()
    {
        Assert.AreNotEqual(Guid.Empty, _sharedDatabase.InstanceId);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Given_DenyDispose_When_Dispose_Then_Disposed(bool deny)
    {
        _sharedDatabase.Reconnect();
        _sharedDatabase.DenyDispose = deny;
        _sharedDatabase.Dispose();
        LastConnection.Then_WasDisposed(!deny);
    }
    
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Given_DenyDispose_When_DisposeAsync_Then_Disposed(bool deny)
    {
        _sharedDatabase.Reconnect();
        _sharedDatabase.DenyDispose = deny;
        await _sharedDatabase.DisposeAsync();
        LastConnection.Then_WasDisposedAsync(!deny);
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_Dispose_Then_TransactionIsDisposed()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        _sharedDatabase.DenyDispose = false;
        _sharedDatabase.Dispose();
        LastConnection.CurrentTransaction.Then_IsDisposed();
        Then_TransactionWasConsumed();
    }

    private void Then_TransactionWasConsumed(int count = 1)
    {
        _transactionEvents.Verify(x =>
            x.Consume(_sharedDatabase, EventArgs.Empty), Times.Exactly(count));
    }

    private void Then_TransactionWasStarted(int count = 1)
    {
        _transactionEvents.Verify(x =>
            x.Start(_sharedDatabase, EventArgs.Empty), Times.Exactly(count));
    }

    [TestMethod]
    public void Given_AConnectionIsMade_When_Dispose_Then_ConnectionIsDisposed()
    {
        _sharedDatabase.Reconnect();
        _connectionFactory.Then_ConnectionsOpened(1);
        LastConnection.Then_ConnectionWasOpened();
        _sharedDatabase.DenyDispose = false;
        _sharedDatabase.Dispose();
        LastConnection.Then_WasDisposed();
    }

    [TestMethod]
    public void Given_ThereIsNoTransaction_When_RollbackTransaction_Then_Throws()
    {
        Assert.IsNull(_sharedDatabase.DbTransaction);
        Assert.ThrowsExactly<SharedDatabaseException>(_sharedDatabase.RollbackTransaction);
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_RollbackTransaction_Then_RolledBack_And_TransactionIsConsumed()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        _sharedDatabase.RollbackTransaction();
        LastConnection.CurrentTransaction.Then_IsRolledBack();
        Then_TransactionWasConsumed();
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_Reconnect_Then_TransactionIsConsumed_And_TransactionIsDisposed()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        Then_TransactionWasConsumed(0);
        var lastTransaction = LastConnection.CurrentTransaction;
        _sharedDatabase.Reconnect();
        lastTransaction.Then_IsDisposed();
        Then_TransactionWasConsumed();
    }

    [TestMethod]
    public void
        Given_AConnectionIsMade_When_Reconnect_Then_ConnectionIsClosed_And_ConnectionIsDisposed_And_ANewConnectionIsMade()
    {
        _sharedDatabase.Reconnect();
        var originalConnection = LastConnection;
        _sharedDatabase.Reconnect();
        _connectionFactory.Then_ConnectionsOpened(2);
        originalConnection.Mock.Verify(x => x.Dispose(), Times.Once);
        Assert.AreNotSame(originalConnection.Object.Connection, _sharedDatabase.DbConnection);
    }

    [TestMethod]
    public void Given_AConnectionIsNotMade_When_Reconnect_Then_ANewConnectionIsMade()
    {
        _sharedDatabase.Reconnect();
        _connectionFactory.Then_ConnectionsOpened(1);
        Assert.AreSame(LastConnection.Object.Connection, _sharedDatabase.DbConnection);
    }

    [TestMethod]
    public void Given_DenyDispose_When_Reconnection_Then_Throws()
    {
        _sharedDatabase.DenyDispose = true;
        Assert.ThrowsExactly<SharedDatabaseException>(_sharedDatabase.Reconnect);
    }

    [TestMethod]
    public void Given_ThereIsNoTransaction_When_RollbackToSavepoint_Then_Throws()
    {
        _sharedDatabase.Reconnect();
        Assert.IsNull(_sharedDatabase.DbTransaction);
        Assert.ThrowsExactly<SharedDatabaseException>(() =>
            _sharedDatabase.RollbackToSavepoint("Savepoint1"));
    }

    [TestMethod]
    public void Given_ThereIsASavepoint_When_RollbackToSavepoint_Then_Rollback()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        const string savepointName = "Savepoint1";
        _sharedDatabase.CreateSavepoint(savepointName);
        _sharedDatabase.RollbackToSavepoint(savepointName);
        LastConnection.CurrentTransaction.Then_SavePointWasCreated(savepointName);
        LastConnection.CurrentTransaction.Then_RolledBackToSavepoint(savepointName);
    }

    [TestMethod]
    public void Given_ThereIsNoTransaction_When_CommitTransaction_ThenThrows()
    {
        _sharedDatabase.Reconnect();
        Assert.IsNull(LastConnection.CurrentTransaction);
        Assert.ThrowsExactly<SharedDatabaseException>(_sharedDatabase.CommitTransaction);
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_CommitTransaction_Then_TransactionIsCommitted()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        LastConnection.CurrentTransaction.Then_TransactionIsCommitted(false);
        _sharedDatabase.CommitTransaction();
        LastConnection.CurrentTransaction.Then_TransactionIsCommitted();
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_CommitTransaction_Then_TransactionConsumedEvent()
    {
        _sharedDatabase.BeginTransaction();
        _sharedDatabase.CommitTransaction();
        Then_TransactionWasConsumed();
    }

    [TestMethod]
    public void When_BeginTransaction_Then_TransactionStartedEvent()
    {
        _sharedDatabase.BeginTransaction();
        Then_TransactionWasStarted();
    }

    [TestMethod]
    public void
        Given_NotConnected_When_BeginTransaction_Then_ConnectionIsOpened_And_TransactionIsCreated_And_TransactionStartedEvent()
    {
        _sharedDatabase.BeginTransaction();
        _connectionFactory.Then_ConnectionsOpened(1);
        Then_TransactionWasStarted();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        Assert.AreSame(LastConnection.CurrentTransaction.Object.Transaction, _sharedDatabase.DbTransaction);
    }

    [TestMethod]
    public void
        Given_Connected_When_BeginTransaction_Then_ConnectionIsReused_And_TransactionIsCreated_And_TransactionStartedEvent()
    {
        _sharedDatabase.Reconnect();
        _connectionFactory.Then_ConnectionsOpened(1);
        Assert.IsNull(LastConnection.CurrentTransaction);
        _sharedDatabase.BeginTransaction();
        _connectionFactory.Then_ConnectionsOpened(1);
        Then_TransactionWasStarted();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        Assert.AreSame(LastConnection.CurrentTransaction.Object.Transaction, _sharedDatabase.DbTransaction);
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_BeginTransaction_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Assert.ThrowsExactly<SharedDatabaseException>(_sharedDatabase.BeginTransaction);
    }

    [TestMethod]
    public void Given_ATransactionIsStarted_When_CreateSavepoint_Then_SavepointCreated()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        _sharedDatabase.CreateSavepoint("Savepoint1");
        LastConnection.CurrentTransaction.Then_SavePointWasCreated("Savepoint1");
    }

    [TestMethod]
    public void Given_ThereIsNoTransaction_When_CreateSavepoint_Then_Throws()
    {
        _sharedDatabase.Reconnect();
        Assert.IsNull(LastConnection.CurrentTransaction);
        Assert.ThrowsExactly<SharedDatabaseException>(() => _sharedDatabase.CreateSavepoint("Savepoint1"));
    }

    [TestMethod]
    public void When_Dispose_Then_Disposed()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsFalse(_sharedDatabase.Disposed);
        _sharedDatabase.Dispose();
        Assert.IsTrue(_sharedDatabase.Disposed);
    }
    
    [TestMethod]
    public async Task When_DisposeAsync_Then_Disposed()
    {
        _sharedDatabase.BeginTransaction();
        Assert.IsFalse(_sharedDatabase.Disposed);
        await _sharedDatabase.DisposeAsync();
        Assert.IsTrue(_sharedDatabase.Disposed);
    }

    [TestMethod]
    public void When_DisposedTwice_Then_DisposedOnce()
    {
        _sharedDatabase.BeginTransaction();
        _sharedDatabase.Dispose();
        _sharedDatabase.Dispose();
        LastConnection.Mock.Verify(x => x.Dispose(), Times.Once);
        LastConnection.Mock.Verify(x => x.DisposeAsync(), Times.Never);
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        LastConnection.CurrentTransaction.Mock.Verify(x => x.Dispose(), Times.Once);
        LastConnection.CurrentTransaction.Mock.Verify(x => x.DisposeAsync(), Times.Never);
    }
    
    [TestMethod]
    public async Task When_DisposedAsyncTwice_Then_DisposedOnce()
    {
        _sharedDatabase.BeginTransaction();
        await _sharedDatabase.DisposeAsync();
        await _sharedDatabase.DisposeAsync();
        LastConnection.Mock.Verify(x => x.Dispose(), Times.Never);
        LastConnection.Mock.Verify(x => x.DisposeAsync(), Times.Once);
        Assert.IsNotNull(LastConnection.CurrentTransaction);
        LastConnection.CurrentTransaction.Mock.Verify(x => x.Dispose(), Times.Never);
        LastConnection.CurrentTransaction.Mock.Verify(x => x.DisposeAsync(), Times.Once);
    }

    [TestMethod]
    public void Given_NothingThrows_When_Used_Then_NoThrows()
    {
        _sharedDatabase.Reconnect();
        _sharedDatabase.BeginTransaction();
        _sharedDatabase.CreateSavepoint("Savepoint1");
        _sharedDatabase.RollbackToSavepoint("Savepoint1");
        _sharedDatabase.RollbackTransaction();
        _sharedDatabase.BeginTransaction();
        _sharedDatabase.CommitTransaction();
        _sharedDatabase.Dispose();
    }

    [TestMethod]
    public void Given_ConnectionFactoryThrows_When_BeginTransaction_Then_Throws()
    {
        var expected = _connectionFactory.Given_GetConnectionThrows();
        var thrown = Assert.Throws<Exception>(_sharedDatabase.BeginTransaction);
        Assert.AreSame(expected, thrown);
    }

    [TestMethod]
    public void Given_ConnectionFactoryThrows_When_Reconnect_Then_Throws()
    {
        var expected = _connectionFactory.Given_GetConnectionThrows();
        var thrown = Assert.Throws<Exception>(_sharedDatabase.Reconnect);
        Assert.AreSame(expected, thrown);
    }

    [TestMethod]
    public void Given_ConnectionBeginTransactionThrows_When_BeginTransaction_Then_Throws()
    {
        _sharedDatabase.Reconnect();
        Given_Setup_When_Action_Then_Throws(
            LastConnection.Mock.Setup(m => m.BeginTransaction()),
            _sharedDatabase.BeginTransaction);
    }

    [TestMethod]
    public void Given_TransactionCommitThrows_When_CommitTransaction_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            LastConnection.CurrentTransaction!.Mock.Setup(t => t.Commit()),
            _sharedDatabase.CommitTransaction);
    }

    [TestMethod]
    public void Given_TransactionSaveThrows_When_CreateSavepoint_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            LastConnection.CurrentTransaction!.Mock.Setup(t => t.Save(It.IsAny<string>())),
            () => _sharedDatabase.CreateSavepoint("Savepoint1"));
    }

    [TestMethod]
    public void Given_TransactionRollbackToSavepointThrows_When_RollbackToSavepoint_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            LastConnection.CurrentTransaction!.Mock.Setup(t => t.Rollback(It.IsAny<string>())),
            () => _sharedDatabase.RollbackToSavepoint("Savepoint1"));
    }

    [TestMethod]
    public void Given_TransactionRollbackThrows_When_RollbackTransaction_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            LastConnection.CurrentTransaction!.Mock.Setup(t => t.Rollback()),
            _sharedDatabase.RollbackTransaction);
    }
    
    [TestMethod]
    public void Given_TransactionStartedHandlerThrows_When_BeginTransaction_Then_Throws()
    {
        Given_Setup_When_Action_Then_Throws(
            TransactionStartEventSetup(),
            _sharedDatabase.BeginTransaction);
    }


    [TestMethod]
    public void Given_TransactionConsumedHandlerThrows_When_CommitTransaction_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            TransactionConsumeEventSetup(),
            _sharedDatabase.CommitTransaction);
    }

    [TestMethod]
    public void Given_TransactionConsumedHandlerThrows_When_RollbackTransaction_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            TransactionConsumeEventSetup(),
            _sharedDatabase.RollbackTransaction);
    }

    [TestMethod]
    public void Given_TransactionConsumedHandlerThrows_When_Reconnect_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            TransactionConsumeEventSetup(),
            _sharedDatabase.Reconnect);
    }

    [TestMethod]
    public void Given_TransactionConsumedHandlerThrows_When_Dispose_Then_Throws()
    {
        _sharedDatabase.BeginTransaction();
        Given_Setup_When_Action_Then_Throws(
            TransactionConsumeEventSetup(),
            _sharedDatabase.Dispose);
    }
    
    
    [TestMethod]
    public void Given_ExternalConnection_When_Reconnect_Then_Throws()
    {
        var connection = new MockSystemDataDbConnection();
        var transaction = connection.BeginTransaction();
        _sharedDatabase.SetExternallyManagedConnection(connection, transaction);
        Assert.ThrowsExactly<ExternalDbConnectionException>(_sharedDatabase.Reconnect);
    }

    [TestMethod]
    public void When_SetExternalConnection_Then_ObjectsAreSetup()
    {
        var connection = new MockSystemDataDbConnection();
        var transaction = connection.BeginTransaction();
        _sharedDatabase.SetExternallyManagedConnection(connection, transaction);
        Assert.AreSame(connection, _sharedDatabase.DbConnection);
        Assert.AreSame(transaction, _sharedDatabase.DbTransaction);
    }

    [TestMethod]
    public void Given_ExternalConnection_When_SetExternalAgain_OriginalsAreDisposed()
    {
        var connection = new MockSystemDataDbConnection();
        var transaction = connection.BeginTransaction();
        _sharedDatabase.SetExternallyManagedConnection(connection, transaction);

        var originalConnection = GetInternalConnection();
        Assert.IsNotNull(originalConnection);
        var originalTransaction = GetInternalTransaction();
        Assert.IsNotNull(originalTransaction);

        var connection2 =  new MockSystemDataDbConnection();
        var transaction2 = connection2.BeginTransaction();
        _sharedDatabase.SetExternallyManagedConnection(connection2, transaction2);

        Assert.IsTrue(originalConnection.Disposed);
        Assert.IsTrue(originalTransaction.Disposed);
    }

    private static void Given_Setup_When_Action_Then_Throws<T>(ISetup<T> setup, Action action)
        where T : class
    {
        var ex = new Exception("Test Exception");
        setup.Throws(ex);
        var thrown = Assert.Throws<Exception>(action);
        Assert.AreSame(ex, thrown);
    }

    private static void Given_Setup_When_Action_Then_Throws<T, TResult>(ISetup<T, TResult> setup, Action action)
        where T : class
    {
        var ex = new Exception("Test Exception");
        setup.Throws(ex);
        var thrown = Assert.Throws<Exception>(action);
        Assert.AreSame(ex, thrown);
    }
    
    private ISetup<ITransactionEvents> TransactionStartEventSetup() => 
        _transactionEvents.Setup(x => x.Start(It.IsAny<object?>(), It.IsAny<EventArgs>()));
    private ISetup<ITransactionEvents> TransactionConsumeEventSetup() => 
        _transactionEvents.Setup(x => x.Consume(It.IsAny<object?>(), It.IsAny<EventArgs>()));
    
    // this is specialized and can't easily be made into a generic extension.
    // This is because it 'knows' TSharedDatabase inherits BaseSharedDatabase
    private TField? GetPrivateField<TField>(string name) => (TField?)
        typeof(SharedDatabase)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(_sharedDatabase);

    protected IDbConnection? GetInternalConnection() => 
        GetPrivateField<IDbConnection>("_connection");

    protected IDbTransaction? GetInternalTransaction() =>
        GetPrivateField<IDbTransaction>("_transaction");
}