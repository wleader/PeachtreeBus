using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlDbExists(
    ITestSettings settings,
    ITestConnectionFactory connectionFactory)
    : IDbExists
{
    public bool Exists()
    {
        const string statement =
            """
            SELECT COUNT(*)
            FROM sys.databases
            WHERE Name = '{0}'
            """;
        using var c = connectionFactory.GetServerConnection();
        var result = c.ExecuteScalar<int>(string.Format(statement, settings.DatabaseName));
        return result is 1;
    }
}