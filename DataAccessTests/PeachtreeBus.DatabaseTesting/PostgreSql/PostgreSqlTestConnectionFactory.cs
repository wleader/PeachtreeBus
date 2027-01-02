using System.Data.Common;
using Npgsql;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlTestConnectionFactory(
    ITestSettings settings)
    : ITestConnectionFactory
{
    public DbConnection GetServerConnection() => new NpgsqlConnection(settings.ServerConnectionString);
    public DbConnection GetDatabaseConnection() => new NpgsqlConnection(settings.ConnectionString);
}