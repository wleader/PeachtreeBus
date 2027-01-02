using Dapper;
using PeachtreeBus.Serialization;

namespace PeachtreeBus.Data;

/// <summary>
/// Configures Dapper to be able to convert PeachtreeBus types to PostgreSQL types.
/// </summary>
public class PostgreSqlDapperTypesHandler(
    ISqlMapper sqlMapper,
    ISerializer serializer)
    : BaseDapperTypesHandler(sqlMapper, serializer)
{
    protected override void AddDbSpecificTypeHandlers()
    {
        SqlMapper.AddTypeHandler(new PostgreSqlUtcDateTimeHandler());

        // snake_case names are the norm in Postgre databases.
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
}