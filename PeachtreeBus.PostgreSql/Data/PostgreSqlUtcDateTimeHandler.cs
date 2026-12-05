using System;
using System.Data;

namespace PeachtreeBus.Data;

/// <summary>
/// Converts UtcDataTime for Postgres where we are using the column type timestamptz, which is always in UTC.
/// </summary>
public class PostgreSqlUtcDateTimeHandler : PeachtreeBusTypeHandler<UtcDateTime>
{
    public override void SetValue(IDbDataParameter parameter, UtcDateTime value)
    {
        parameter.Value = value.Value;
    }

    public override UtcDateTime Parse(object value) => new((DateTime)value);
}