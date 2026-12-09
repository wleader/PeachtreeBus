using Microsoft.VisualStudio.TestTools.UnitTesting;
using PeachtreeBus.DatabaseTesting;
using PeachtreeBus.DatabaseTesting.MsSql;
using PeachtreeBus.DatabaseTesting.TestDatabase;

namespace PeachtreeBus.MsSql.EfCore.Tests;

[TestClass]
public static class AssemblyInitialize
{
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        TestServices.Initialize(MsSqlTestComponents.Register);
        var initializer =  TestServices.GetService<IInitializeDatabaseService>();
        initializer.Initialize();
    }

    [AssemblyCleanup]
    public static void Cleanup(TestContext _)
    {
        var initializer =  TestServices.GetService<IInitializeDatabaseService>();
        initializer.Cleanup();
    }
}