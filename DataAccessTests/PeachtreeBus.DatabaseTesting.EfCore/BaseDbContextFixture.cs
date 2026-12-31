using System;
using System.Data;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.EfCore;

public abstract class BaseDbContextFixture<TContext>
    where TContext : DbContext, ITestableDbContext
{
    private ISharedDatabase _sharedDatabase = null!;
    private readonly Mock<IDbConnectionFactory> _connectionFactory = new();
    private ITestConnectionFactory _testConnectionFactory = null!;

    public virtual void TestInitialize()
    {
        _testConnectionFactory = TestServices.GetService<ITestConnectionFactory>();

        CleanupData(_testConnectionFactory.GetDatabaseConnection());

        _connectionFactory.Reset();
        _connectionFactory.Setup(c => c.GetConnection())
            .Returns(() => new DbConnection(_testConnectionFactory.GetDatabaseConnection()));

        _sharedDatabase = new SharedDatabase(_connectionFactory.Object);

    }

    protected abstract TContext CreateContext(ISharedDatabase sharedDatabase);

    protected abstract void CleanupData(System.Data.Common.DbConnection connection);

    public virtual void TestCleanup()
    {
        _sharedDatabase.Dispose();
    }

    [TestMethod]
    public void Then_ContextIsDisposable()
    {
        var context = CreateContext(_sharedDatabase);
        context.Dispose();
        Assert.ThrowsExactly<ObjectDisposedException>(() => _ = context.ChangeTracker);
    }

    [TestMethod]
    public void When_UseContext_Then_ConnectionIsOpened()
    {
        Assert.AreNotEqual(ConnectionState.Open, _sharedDatabase.DbConnection.State);
        var context = CreateContext(_sharedDatabase);
        Assert.IsFalse(context.AuditLogs.Any());
        Assert.AreEqual(ConnectionState.Open, _sharedDatabase.DbConnection.State);
    }

    [TestMethod]
    public void Given_SharedDbHasTransaction_When_CreateContext_Then_TransactionIsEnlisted()
    {
        // start with  transaction before the context is created
        _sharedDatabase.BeginTransaction();
        using (var context = CreateContext(_sharedDatabase))
        {
            context.AuditLogs.Add(new() { Occurred = DateTime.UtcNow, Message = "TestMessage" });
            context.SaveChanges();
            _sharedDatabase.RollbackTransaction();
        }

        using (var context = CreateContext(_sharedDatabase))
        {
            Assert.IsFalse(context.AuditLogs.Any());
        }
    }

    [TestMethod]
    public void Given_Context_When_SharedDbBeginsTransaction_Then_TransactionIsEnlisted()
    {
        // create the context, then start the transaction.
        using (var context = CreateContext(_sharedDatabase))
        {
            _sharedDatabase.BeginTransaction();
            context.AuditLogs.Add(new() { Occurred = DateTime.UtcNow, Message = "TestMessage" });
            context.SaveChanges();
            _sharedDatabase.RollbackTransaction();
        }

        using (var context = CreateContext(_sharedDatabase))
        {
            Assert.IsFalse(context.AuditLogs.Any());
        }
    }

}
