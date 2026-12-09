using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlCreateDb(
    ITestSettings settings,
    ITestConnectionFactory connectionFactory) : ICreateDb
{
     public void Create()
     {
         const string statement = "CREATE DATABASE {0}";
         using var c = connectionFactory.GetServerConnection();
         c.ExecuteNonQuery(string.Format(statement, settings.DatabaseName));
     }
}