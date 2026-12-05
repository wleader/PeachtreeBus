using System.Threading;

namespace PeachtreeBus.DatabaseSharing;

public interface ISharedDatabaseFactory
{
    public ISharedDatabase GetSharedDatabase();
}

public class SharedDatabaseFactory(
    IDbConnectionFactory connectionFactory,
    IShareObjectsBetweenScopes shareObjectsBetweenScopes)
    : ISharedDatabaseFactory
{
    private readonly Lock _lockObject = new();
    public ISharedDatabase GetSharedDatabase()
    {
        lock (_lockObject)
        {
            return shareObjectsBetweenScopes.SharedDatabase ??= new SharedDatabase(connectionFactory);
        }
    }
}