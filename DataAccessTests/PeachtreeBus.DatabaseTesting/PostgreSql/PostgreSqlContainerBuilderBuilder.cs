using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using PeachtreeBus.DatabaseTesting.TestDatabase;
using Testcontainers.PostgreSql;

namespace PeachtreeBus.DatabaseTesting.PostgreSql;

public class PostgreSqlContainerBuilderBuilder(
    ITestSettings settings)
    : IDatabaseContainerBuilder
{
    public IDatabaseContainer Build()
    {
        var image = new DockerImage(settings.ContainerImage);
        var result = new PostgreSqlBuilder(image)
            .WithName("peachtree-bus-tests-pgsql")
            .WithReuse(settings.ReuseContainer)
            .WithLabel("reuse-id", "peachtree-bus-tests-pgsql");
        if (settings.PersistContainerData)
        {
            result = result.WithVolumeMount("peachtree-bus-tests-pgsql-persistent-data", "/var/lib/postgresql/data");
        }
        return result.Build();
    }
}