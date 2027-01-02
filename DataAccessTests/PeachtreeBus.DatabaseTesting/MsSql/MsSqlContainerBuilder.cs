using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using PeachtreeBus.DatabaseTesting.TestDatabase;
using Testcontainers.MsSql;

namespace PeachtreeBus.DatabaseTesting.MsSql;

public class MsSqlContainerBuilder(
    ITestSettings settings) : IDatabaseContainerBuilder 
{
    public IDatabaseContainer Build()
    {
        var image = new DockerImage(settings.ContainerImage);
        
        var result = new MsSqlBuilder(image)
            .WithName("peachtree-bus-tests-mssql")
            .WithReuse(settings.ReuseContainer)
            .WithLabel("reuse-id", "peachtree-bus-tests-mssql")
            // if you change the password, you will need to remove the old persisted data,
            // because the persisted data will contain the old password.
            // therefore, a hard-coded password avoids changes.
            .WithPassword("YourStrong(!)Password");

        if (settings.PersistContainerData)
        {
            result = result.WithVolumeMount("peachtree-bus-tests-mssql-persistent-data", "/var/opt/mssql");
        }

        return result.Build();
    }
}