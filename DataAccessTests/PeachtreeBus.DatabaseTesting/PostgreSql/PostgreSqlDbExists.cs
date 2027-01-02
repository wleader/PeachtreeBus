using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlDbExists(
    ITestConnectionFactory connectionFactory,
    ITestSettings settings) : IDbExists
{
    public bool Exists()
    {
         const string statement =
             """
             SELECT COUNT(*)
             FROM pg_database
             WHERE datname = '{0}'
             """;
        using var c = connectionFactory.GetServerConnection();
        var result = c.ExecuteScalar<long>(string.Format(statement, settings.DatabaseName));
        return result is 1;
    }
}