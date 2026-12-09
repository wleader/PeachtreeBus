using System.Data.Common;

namespace PeachtreeBus.DatabaseTesting.TestDatabase;

/// <summary>
/// A Connection to the database server, but not a specific database.
/// </summary>
public interface ITestConnectionFactory
{
    DbConnection GetServerConnection(); 
    DbConnection GetDatabaseConnection();
}
