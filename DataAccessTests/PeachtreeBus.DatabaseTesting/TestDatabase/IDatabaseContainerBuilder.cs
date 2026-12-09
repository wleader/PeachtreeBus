using DotNet.Testcontainers.Containers;

namespace PeachtreeBus.DatabaseTesting.TestDatabase;

public interface IDatabaseContainerBuilder
{
    IDatabaseContainer Build();
}