using System.Threading;
using Moq;

namespace PeachtreeBus.DatabaseSharing.Tests;

public class MockTransaction
{
    public Mock<IDbTransaction> Mock { get;} = new();
    public IDbTransaction Object => Mock.Object;
    
    public MockTransaction() => Reset();
    private readonly Mock<System.Data.Common.DbTransaction> _transaction = new();
    
    public void Reset()
    {
        _transaction.Reset();
        
        Mock.Reset();
        Mock.SetupGet(x => x.Transaction)
            .Returns(() => _transaction.Object);
    }

    public void Then_IsDisposed() =>
        Mock.Verify(x => x.Dispose(), Times.AtLeastOnce);
    
    public void Then_IsRolledBack() => 
        Mock.Verify(x => x.Rollback(), Times.AtLeastOnce);

    public void Then_RolledBackToSavepoint(string transactionName) => 
        Mock.Verify(x => x.Rollback(transactionName), Times.Once);
    
    public void Then_TransactionIsCommitted(bool committed = true) =>
        Mock.Verify(x => x.Commit(), Times.Exactly(committed ? 1 : 0));
    
    public void Then_SavePointWasCreated(string transactionName) =>
        Mock.Verify(x => x.Save(transactionName), Times.Once);
}