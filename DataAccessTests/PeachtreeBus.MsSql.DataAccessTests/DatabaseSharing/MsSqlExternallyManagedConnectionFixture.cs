using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DataAccessTests.DatabaseSharing;
using PeachtreeBus.DatabaseSharing;

namespace PeachtreeBus.MsSql.DataAccessTests.DatabaseSharing;

[TestClass]
public class MsSqlExternallyManagedConnectionFixture : BaseExternallyManagedConnectionFixture<
    ISqlConnectionFactory, MsSqlSharedDatabase, ISqlConnection,  ISqlTransaction, SqlConnection, SqlTransaction>
{
    [TestInitialize]
    public override void Initialize()
    {
        base.Initialize();
    }
}