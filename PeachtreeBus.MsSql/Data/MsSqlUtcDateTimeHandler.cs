using System;
using System.Data;

namespace PeachtreeBus.Data;

/// <summary>
/// /// Ensures that DateTimes are always persisted and read as UTC.
/// </summary>
public class MsSqlUtcDateTimeHandler : PeachtreeBusTypeHandler<UtcDateTime>
{
    public override void SetValue(IDbDataParameter parameter, UtcDateTime value)
    {
        parameter.DbType = DbType.DateTime2;
        parameter.Value = value.Value;
    }

    public override UtcDateTime Parse(object value) =>
        new(DateTime.SpecifyKind((DateTime)value, DateTimeKind.Utc));
}