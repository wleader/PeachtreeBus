using System.Diagnostics.CodeAnalysis;

namespace PeachtreeBus.Data;

public interface ISqlMapper
{
    void AddTypeHandler<T>(Dapper.SqlMapper.TypeHandler<T> value);
}

/// <summary>
/// Puts an interface on Dapper's static SqlMapper to for testability.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Pass through code only")]
public class SqlMapper : ISqlMapper
{
    public void AddTypeHandler<T>(Dapper.SqlMapper.TypeHandler<T> value) =>
        Dapper.SqlMapper.AddTypeHandler(value);
}