namespace PeachtreeBus.DatabaseTesting.TestDatabase;

/// <summary>
/// Creates an empty database with no structure.
/// </summary>
public interface ICreateDb
{
    void Create();
}

/// <summary>
/// Checks if the database exists
/// </summary>
public interface IDbExists
{
    bool Exists();
}

/// <summary>
/// Drops an existing database.
/// </summary>
public interface IDropDb
{
    void Drop();
}

/// <summary>
/// Creates the schemas and tables in a database.
/// </summary>
public interface IScaffoldDb
{
    void Scaffold();
}

public interface IPrepareTestDatabase
{
    void Prepare();
}

public class PrepareTestDatabase(
    ITestSettings settings,
    IDbExists dbExists,
    IDropDb dropDb,
    ICreateDb createDb,
    IScaffoldDb scaffoldDb)
    : IPrepareTestDatabase
{
    public void Prepare()
    {
        if (settings.RecreateDatabase && dbExists.Exists())
        {
            dropDb.Drop();
            Assert.IsFalse(dbExists.Exists(), "Could not drop the existing database.");
        }

        if (!dbExists.Exists())
        {
            createDb.Create();
            Assert.IsTrue(dbExists.Exists(), "Could not create the test database.");
            scaffoldDb.Scaffold();
        }

        Assert.IsTrue(dbExists.Exists(),
            $"Test Database does not exist.");
    }
}