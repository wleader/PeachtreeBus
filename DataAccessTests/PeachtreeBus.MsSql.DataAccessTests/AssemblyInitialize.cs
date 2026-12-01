using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.Core.Tests.Fakes;
using PeachtreeBus.Data;
using PeachtreeBus.DataAccessTests;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.DatabaseTesting;
using PeachtreeBus.DatabaseTesting.MsSql;
using PeachtreeBus.Errors;
using PeachtreeBus.Management;
using PeachtreeBus.Serialization;

namespace PeachtreeBus.MsSql.DataAccessTests;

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
            c.AddScoped<IManagementDataAccess, MsSqlManagementDataAccess>();
            c.AddScoped<IBusDataAccess, MsSqlBusDataAccess>();
            c.AddScoped<MsSqlSharedDatabase>();
            c.AddScoped<IMsSqlSharedDatabase>(sp => sp.GetRequiredService<MsSqlSharedDatabase>());
            c.AddScoped<ISharedDatabase>(sp => sp.GetRequiredService<MsSqlSharedDatabase>());
            c.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
            c.AddSingleton<IProvideDbConnectionString, ProvideDbConnectionString>();
            c.AddScoped<IDapperMethods, DapperMethods>();
            c.AddSingleton<ISqlMapper, SqlMapper>();
            c.AddSingleton<IDapperTypesHandler, MsSqlDapperTypesHandler>();
            c.AddSingleton<ISerializer, DefaultSerializer>();
            c.AddTransient<ICircuitBreakerProvider, FakeBreakerProvider>();
            c.AddTransient<ITestDataAccess, MsSqlTestDataAccess>();
            c.AddSingleton<ITestConfig, TestConfig>();
            c.AddSingleton<IInitializeTestDatabase, MsSqlInitializeDatabase>();
            c.AddSingleton<IManageTestDatabase, MsSqlDatabaseManagement>();
            c.AddSingleton<IMsSqlTestSettings, MsSqlTestSettings>();
            c.AddTransient<ITestSettings>(sp => sp.GetRequiredService<IMsSqlTestSettings>());
        });
        
        // This forces the Dapper Type Handlers to get registered.
        TestServices.GetService<IDapperTypesHandler>().Configure();
        
        var initializer =  TestServices.GetService<IInitializeTestDatabase>();
        initializer.Initialize();
    }

    [AssemblyCleanup]
    public static void Cleanup(TestContext _)
    {
        var initializer =  TestServices.GetService<IInitializeTestDatabase>();
        initializer.Cleanup();
    }
}
