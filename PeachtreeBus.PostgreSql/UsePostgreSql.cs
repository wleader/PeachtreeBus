using PeachtreeBus.Data;
using PeachtreeBus.DatabaseSharing;

namespace PeachtreeBus;

public class UsePostgreSql : IRegisterBusDataAccess
{
    public void Register(IRegistrationProvider provider)
    {
        provider.RegisterScoped<IBusDataAccess, PostgreSqlBusDataAccess>();
        provider.RegisterSingleton<IDbConnectionFactory, PostgreSqlConnectionFactory>();
        provider.RegisterSingleton<IDapperTypesHandler, PostgreSqlDapperTypesHandler>();
    }
}