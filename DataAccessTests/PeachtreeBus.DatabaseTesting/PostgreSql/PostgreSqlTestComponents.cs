using Microsoft.Extensions.DependencyInjection;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public static class PostgreSqlTestComponents
{
    public static void Register(ServiceCollection c)
    {
        c.AddSingleton<IPostgreSqlTestSettings, PostgreSqlTestSettings>();
        c.AddSingleton<IDbExists, PostgreSqlDbExists>();
        c.AddSingleton<ICreateDb, PostgreSqlCreateDb>();
        c.AddSingleton<IDropDb, PostgreSqlDropDb>();
        c.AddSingleton<IScaffoldDb, PostgreSqlScaffoldDb>();
        c.AddSingleton<ITestConnectionFactory, PostgreSqlTestConnectionFactory>();
        c.AddSingleton<IDatabaseContainerBuilder, PostgreSqlContainerBuilderBuilder>();
        c.AddSingleton<IConfigureConnectionStrings, PostgreSqlConfigureConnectionStrings>();
        c.AddTransient<ITestSettings>(sp => sp.GetRequiredService<IPostgreSqlTestSettings>());

        // if we start to have a lot of these, then they could go into their own method.
        c.AddSingleton<IInitializeDatabaseService, InitializeDatabaseService>();
        c.AddSingleton<IPrepareTestDatabase, PrepareTestDatabase>();
    }
}