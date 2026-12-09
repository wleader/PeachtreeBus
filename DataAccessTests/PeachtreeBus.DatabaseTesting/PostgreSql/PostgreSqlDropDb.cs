using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlDropDb(ITestSettings settings,
    ITestConnectionFactory connectionFactory) : IDropDb
{
    public void Drop()
    {
         const string statement =
             """
             DROP DATABASE IF EXISTS {0};
             """;
         using var c = connectionFactory.GetServerConnection();
         c.ExecuteNonQuery(string.Format(statement, settings.DatabaseName));
    }
}