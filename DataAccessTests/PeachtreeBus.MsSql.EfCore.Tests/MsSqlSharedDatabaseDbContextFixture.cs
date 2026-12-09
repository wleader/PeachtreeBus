using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting.EfCore;
using PeachtreeBus.DatabaseTesting.MsSql;

namespace PeachtreeBus.MsSql.EfCore.Tests;

[TestClass]
public class MsSqlSharedDatabaseDbContextFixture : BaseDbContextFixture<MsSqlTestableContext>
{
    [TestInitialize]
    public override void TestInitialize() => base.TestInitialize();

    protected override MsSqlTestableContext CreateContext(ISharedDatabase sharedDatabase) => new(sharedDatabase);

    protected override void CleanupData(System.Data.Common.DbConnection connection) => 
        connection.ExecuteNonQuery("TRUNCATE TABLE [ExampleApp].[AuditLog]");

    [TestCleanup]
    public override void TestCleanup() => base.TestCleanup();
}
