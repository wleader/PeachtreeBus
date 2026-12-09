using Microsoft.Data.SqlClient;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlConfigureConnectionStrings(
    ITestSettings settings)
    : IConfigureConnectionStrings
{
    public void Initialize(string containerConnectionString)
    {
        settings.ServerConnectionString = containerConnectionString;
        var testDbConnectionString = new SqlConnectionStringBuilder(containerConnectionString)
        {
            InitialCatalog = settings.DatabaseName,
        };
        settings.ConnectionString = testDbConnectionString.ConnectionString;
    }
}