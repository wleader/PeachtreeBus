using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Core.Tests.Fakes;
using PeachtreeBus.Data;
using PeachtreeBus.DataAccessTests;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting;
using PeachtreeBus.DatabaseTesting.PostgreSql;
using PeachtreeBus.Errors;
using PeachtreeBus.Management;
using PeachtreeBus.Serialization;

namespace PeachtreeBus.PostgreSql.DataAccessTests;

[TestClass]
public static class AssemblyInitialize
{
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        TestServices.Initialize(c =>
        {
            // is something needed here?
            c.AddFakeLogging();
            c.AddScoped<IManagementDataAccess, PostgreSqlManagementDataAccess>();
            c.AddScoped<IBusDataAccess, PostgreSqlBusDataAccess>();
            c.AddScoped<NpgSqlSharedDatabase>();
            c.AddScoped<INpgSqlSharedDatabase>(sp => sp.GetRequiredService<NpgSqlSharedDatabase>());
            c.AddScoped<ISharedDatabase>(sp => sp.GetRequiredService<NpgSqlSharedDatabase>());
            c.AddSingleton<INpgSqlConnectionFactory, NpgSqlConnectionFactory>();
            c.AddSingleton<IProvideDbConnectionString, ProvideDbConnectionString>();
            c.AddScoped<IDapperMethods, DapperMethods>();
            c.AddSingleton<ISqlMapper, SqlMapper>();
            c.AddSingleton<IDapperTypesHandler, NpgSqlDapperTypesHandler>();
            c.AddSingleton<ISerializer, DefaultSerializer>();
            c.AddTransient<ICircuitBreakerProvider, FakeBreakerProvider>();
            c.AddTransient<ITestDataAccess, PostgreSqlTestDataAccess>();
            c.AddSingleton<ITestConfig, TestConfig>();
            c.AddSingleton<IInitializeTestDatabase, PostgresInitializeTestDatabase>();
            c.AddSingleton<IPostgreSqlTestSettings, PostgreSqlTestSettings>();
            c.AddTransient<ITestSettings>(sp => sp.GetRequiredService<IPostgreSqlTestSettings>());
            c.AddSingleton<IInitializeTestDatabase, PostgresInitializeTestDatabase>();
            c.AddSingleton<IManageTestDatabase, PostgresManageTestDatabase>();
        });

        // this forced the Dapper Type handlers to get configured.
        TestServices.GetService<IDapperTypesHandler>().Configure();
        
        var initializer = TestServices.GetService<IInitializeTestDatabase>();
        initializer.Initialize();
    }
}
