using Dapper;
using PeachtreeBus.Serialization;

namespace PeachtreeBus.Data;

/// <summary>
/// Configures Dapper to be able to convert PeachtreeBus types to PostgreSql types.
/// </summary>
public class NpgSqlDapperTypesHandler(
    ISqlMapper sqlMapper,
    ISerializer serializer)
    : BaseDapperTypesHandler(sqlMapper, serializer)
{
    protected override void AddDbSpecificTypeHandlers()
    {
        SqlMapper.AddTypeHandler(new NpgSqlUtcDateTimeHandler());

        // snake_case names are the norm in Postgre databases.
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
}