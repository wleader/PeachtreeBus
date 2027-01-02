using System.Data.Common;
using Microsoft.Data.SqlClient;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlTestConnectionFactory(
    ITestSettings settings)
    : ITestConnectionFactory
{
    public DbConnection GetServerConnection() => new SqlConnection(settings.ServerConnectionString);
    public DbConnection GetDatabaseConnection() => new SqlConnection(settings.ConnectionString);
}