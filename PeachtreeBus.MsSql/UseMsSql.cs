using PeachtreeBus.Data;
using PeachtreeBus.DatabaseSharing;
using PeachtreeBus.Management;

namespace PeachtreeBus;

public class UseMsSql : IRegisterBusDataAccess
{
    public void Register(IRegistrationProvider provider)
    {
        provider.RegisterScoped<IBusDataAccess, MsSqlBusDataAccess>();
        provider.RegisterSingleton<IDbConnectionFactory, MsSqlConnectionFactory>();
        provider.RegisterSingleton<IDapperTypesHandler, MsSqlDapperTypesHandler>();
        provider.RegisterScoped<IManagementDataAccess, MsSqlManagementDataAccess>();
    }
}