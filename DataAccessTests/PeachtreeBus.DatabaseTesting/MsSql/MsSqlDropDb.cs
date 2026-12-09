using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlDropDb(
    ITestSettings settings,
    ITestConnectionFactory connectionFactory)
    : IDropDb
{
    public void Drop()
    {
        const string statement =
            """
            ALTER DATABASE [{0}]
            SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
            DROP DATABASE {0}
            """;
        using var c = connectionFactory.GetServerConnection();
        c.ExecuteNonQuery(string.Format(statement, settings.DatabaseName));
    }
}