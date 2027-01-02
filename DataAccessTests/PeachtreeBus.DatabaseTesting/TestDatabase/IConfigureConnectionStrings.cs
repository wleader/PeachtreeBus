namespace PeachtreeBus.DatabaseTesting.TestDatabase;

public interface IConfigureConnectionStrings
{
    void Initialize(string containerConnectionString);
}