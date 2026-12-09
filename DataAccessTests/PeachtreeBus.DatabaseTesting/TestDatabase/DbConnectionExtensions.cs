using System.Data;
using System.Data.Common;

namespace PeachtreeBus.DatabaseTesting.TestDatabase;

public static class DbConnectionExtensions
{
    public static DbConnection OpenIfNeeded(this DbConnection connection)
    {
        if (connection.State != ConnectionState.Open)
            connection.Open();
        return connection;
    }
}