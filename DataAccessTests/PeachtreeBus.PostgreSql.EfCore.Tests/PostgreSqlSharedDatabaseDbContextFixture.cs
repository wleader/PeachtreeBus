using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting.EfCore;
using PeachtreeBus.DatabaseTesting.PostgreSql;

namespace PeachtreeBus.PostgreSql.EfCore.Tests;

[TestClass]
public class PostgreSqlSharedDatabaseDbContextFixture : BaseDbContextFixture<PostgreSqlTestableContext>
{
    [TestInitialize]
    public override void TestInitialize() => base.TestInitialize();

    protected override PostgreSqlTestableContext CreateContext(ISharedDatabase sharedDatabase) => new(sharedDatabase);

    protected override void CleanupData(System.Data.Common.DbConnection connection) => 
        connection.ExecuteNonQuery("TRUNCATE TABLE example_app.audit_log;");

    [TestCleanup]
    public override void TestCleanup() => base.TestCleanup();
}
