using PeachtreeBus.Serialization;

namespace PeachtreeBus.Data;

public class MsSqlDapperTypesHandler(
    ISqlMapper sqlMapper,
    ISerializer serializer)
    : BaseDapperTypesHandler(sqlMapper, serializer)
{
    protected override void AddDbSpecificTypeHandlers()
    {
        SqlMapper.AddTypeHandler(new MsSqlUtcDateTimeHandler());
    }
}