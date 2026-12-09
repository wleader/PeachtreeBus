using Microsoft.SqlServer.Dac;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlScaffoldDb(
    IMsSqlTestSettings settings)
    : IScaffoldDb
{
    public void Scaffold()
    {
        var dacpac = DacPackage.Load(settings.DacPacFile);
        var dacService = new DacServices(settings.ConnectionString);
        dacService.Deploy(dacpac, settings.DatabaseName, true);
    }
}