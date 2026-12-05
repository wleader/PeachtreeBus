using Npgsql;

namespace PeachtreeBus.DatabaseSharing;

public class PostgreSqlConnectionFactory(
    IProvideDbConnectionString provideConnectionString)
    : IDbConnectionFactory
{
    public IDbConnection GetConnection() =>
        new DbConnection(
            new NpgsqlConnection(
                provideConnectionString.GetDbConnectionString()));
}