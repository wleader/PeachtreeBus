using System.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using PeachtreeBus.DataAccessTests.DatabaseSharing;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting;

namespace PeachtreeBus.PostgreSql.DataAccessTests.DatabaseSharing;

[TestClass]
public class PostgreSqlExternallyManagedConnectionFixture : BaseExternallyManagedConnectionFixture<
    INpgSqlConnectionFactory,  NpgSqlSharedDatabase, INpgSqlConnection, INpgSqlTransaction, NpgsqlConnection, NpgsqlTransaction>
{
    [TestInitialize]
    public override void Initialize()
    {
        base.Initialize();
    }
}