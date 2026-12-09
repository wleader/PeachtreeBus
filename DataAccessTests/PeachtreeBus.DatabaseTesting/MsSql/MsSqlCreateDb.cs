using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlCreateDb(
    ITestSettings settings,
    ITestConnectionFactory connectionFactory)
    : ICreateDb
{
    public void Create()
    {
        // Create Database statement can't be parameterized,
        // We have to resort to string formatting.
        const string statement = "CREATE DATABASE {0}";
        using var c = connectionFactory.GetServerConnection();
        c.ExecuteNonQuery(string.Format(statement, settings.DatabaseName));
    }
}