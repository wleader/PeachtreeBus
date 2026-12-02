using System.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting;

namespace PeachtreeBus.DataAccessTests.DatabaseSharing;

public abstract class BaseExternallyManagedConnectionFixture<
    TConnectionFactory, TSharedDatabase, TConnectionInterface, TTransactionInterface, TConnection, TTransaction>
    where TConnectionFactory : IDbConnectionFactory<TConnectionInterface>
    where TSharedDatabase : BaseSharedDatabase<TConnection, TConnectionInterface, TTransaction, TTransactionInterface>
    where TConnectionInterface : class, IBaseConnection<TConnection, TTransaction, TTransactionInterface>
    where TConnection : System.Data.Common.DbConnection
    where TTransaction : System.Data.Common.DbTransaction
    where TTransactionInterface : class, IBaseTransaction<TTransaction>
{
    protected IServiceScope Scope = null!;
    
    public virtual void Initialize()
    {
        Scope = TestServices.ServiceProvider.CreateScope();
    }

    [TestMethod]
    public void Given_SharedDatabaseWithExternalConnection_When_Dispose_Then_ExternalConnectionIsNotDisposed()
    {
        var factory = Scope.ServiceProvider.GetRequiredService<TConnectionFactory>();
        var connection = factory.GetConnection();
        connection.Open();
        var transaction = connection.BeginTransaction();
        var sharedDb = Scope.ServiceProvider.GetRequiredService<TSharedDatabase>();
        sharedDb.SetExternallyManagedConnection(connection.Connection, transaction.Transaction);
        
        sharedDb.Dispose();
        
        Assert.AreEqual(ConnectionState.Open, connection.State);
        Assert.IsFalse(transaction.Disposed);
        Assert.IsFalse(connection.Disposed);
    }
}