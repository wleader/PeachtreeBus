using System.IO;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlScaffoldDb(
    IPostgreSqlTestSettings settings,
    ITestConnectionFactory connectionFactory)
    : IScaffoldDb
{
    public void Scaffold()
    {
         var script = File.ReadAllText(settings.InitializeScript);
         using var c = connectionFactory.GetDatabaseConnection();
         c.ExecuteNonQuery(script);
    }
}