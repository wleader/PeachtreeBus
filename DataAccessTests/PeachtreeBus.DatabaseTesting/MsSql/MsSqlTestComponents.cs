using Microsoft.Extensions.DependencyInjection;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public static class MsSqlTestComponents
{
    public static void Register(ServiceCollection c)
    {
        c.AddSingleton<IMsSqlTestSettings, MsSqlTestSettings>();
        c.AddSingleton<IDbExists, MsSqlDbExists>();
        c.AddSingleton<ICreateDb, MsSqlCreateDb>();
        c.AddSingleton<IDropDb, MsSqlDropDb>();
        c.AddSingleton<IScaffoldDb, MsSqlScaffoldDb>();
        c.AddSingleton<ITestConnectionFactory, MsSqlTestConnectionFactory>();
        c.AddSingleton<IDatabaseContainerBuilder, MsSqlContainerBuilder>();
        c.AddSingleton<IConfigureConnectionStrings, MsSqlConfigureConnectionStrings>();
        c.AddTransient<ITestSettings>(sp => sp.GetRequiredService<IMsSqlTestSettings>());

        // if we start to have a lot of these, then they could go into their own method.
        c.AddSingleton<IInitializeDatabaseService, InitializeDatabaseService>();
        c.AddSingleton<IPrepareTestDatabase, PrepareTestDatabase>();
    }
}