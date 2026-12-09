using Npgsql;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlConfigureConnectionStrings(
    ITestSettings settings)
    : IConfigureConnectionStrings
{
    public void Initialize(string containerConnectionString)
    {
        settings.ServerConnectionString = containerConnectionString;
        var dbConnectionString = new NpgsqlConnectionStringBuilder(containerConnectionString)
        {
            Database = settings.DatabaseName,
        };
        settings.ConnectionString = dbConnectionString.ConnectionString;
    }
}