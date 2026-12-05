using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DatabaseTesting;
using PeachtreeBus.DatabaseTesting.MsSql;

namespace PeachtreeBus.MsSql.EfCore.Tests;

[TestClass]
public static class AssemblyInitialize
{
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        TestServices.Initialize(c =>
        {
            c.AddSingleton<IInitializeTestDatabase, MsSqlInitializeDatabase>();
            c.AddSingleton<IMsSqlTestSettings, MsSqlTestSettings>();
            c.AddSingleton<IManageTestDatabase, MsSqlDatabaseManagement>();
            c.AddTransient(GetTestSettings());
        });

        var initializer =  TestServices.GetService<IInitializeTestDatabase>();
        initializer.Initialize();
    }

    [ExcludeFromCodeCoverage(Justification = "This is not used if the database doesn't need to be recreated.")]
    private static Func<IServiceProvider, ITestSettings> GetTestSettings()
    {
        return sp => sp.GetRequiredService<IMsSqlTestSettings>();
    }

    [AssemblyCleanup]
    public static void Cleanup(TestContext _)
    {
        var initializer =  TestServices.GetService<IInitializeTestDatabase>();
        initializer.Cleanup();
    }
}