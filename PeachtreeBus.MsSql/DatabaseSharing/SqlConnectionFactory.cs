using Microsoft.Data.SqlClient;

namespace PeachtreeBus.DatabaseSharing;

/// <summary>
/// Creates a connection to a Microsoft SQL Server database using the Dependency Injected Connection String Provider.
/// </summary>
public class MsSqlConnectionFactory(
    IProvideDbConnectionString provideConnectionString)
    : IDbConnectionFactory
{
    public IDbConnection GetConnection() => 
        new DbConnection(
            new SqlConnection(
                provideConnectionString.GetDbConnectionString()));
}