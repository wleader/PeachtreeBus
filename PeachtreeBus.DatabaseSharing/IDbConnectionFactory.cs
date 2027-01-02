namespace PeachtreeBus.DatabaseSharing;

public interface IDbConnectionFactory
{
    /// <summary>
    /// Creates a new Database Connection.
    /// </summary>
    IDbConnection GetConnection();
}