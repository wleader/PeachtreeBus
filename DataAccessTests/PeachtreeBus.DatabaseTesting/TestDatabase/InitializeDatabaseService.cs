using System;
using DotNet.Testcontainers.Containers;

namespace PeachtreeBus.DatabaseTesting.TestDatabase;

public interface IInitializeDatabaseService
{
    void Initialize();
    void Cleanup();
}

public class InitializeDatabaseService(
    ITestSettings settings,
    IDatabaseContainerBuilder databaseContainerBuilder,
    IConfigureConnectionStrings configureConnectionStrings,
    IPrepareTestDatabase prepareTestDatabase)
    : IInitializeDatabaseService
{
    private IDatabaseContainer? _container;

    private const string StartContainerExceptionMessage =
        "Exception initializing a containerized {0} for the tests. " +
        "Check that a Docker Engine API provider such as Docker Desktop or Podman is installed and running.";

    public void Initialize()
    {
        _container = StartContainer();
        configureConnectionStrings.Initialize(_container.GetConnectionString());
        prepareTestDatabase.Prepare();
    }

    private IDatabaseContainer StartContainer()
    {
        try
        {
            var c = databaseContainerBuilder.Build();
            c.StartAsync().GetAwaiter().GetResult();
            return c;
        }
        catch (Exception ex)
        {
            throw new ApplicationException(
                string.Format(StartContainerExceptionMessage, settings.DatabaseType),
                ex);
        }
    }

    public void Cleanup()
    {
        // Disposing tells the Docker API to stop the container.
        // If we want to reuse the container, don't dispose.
        if (!settings.ReuseContainer)
            _container?.DisposeAsync().Wait();
    }
}
