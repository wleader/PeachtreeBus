using PeachtreeBus.Sagas;
using PeachtreeBus.Serialization;
using PeachtreeBus.Subscriptions;
using System;
using System.Data;
using System.Diagnostics.CodeAnalysis;

namespace PeachtreeBus.Data;

public abstract class PeachtreeBusTypeHandler<T> : Dapper.SqlMapper.TypeHandler<T>;

public class SerializedDataHandler : PeachtreeBusTypeHandler<SerializedData>
{
    public override void SetValue(IDbDataParameter parameter, SerializedData value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = value.Value;
    }

    public override SerializedData Parse(object value) => new((string)value);
}

public class SagaKeyHandler : PeachtreeBusTypeHandler<SagaKey>
{
    public override SagaKey Parse(object value) => new((string)value);

    public override void SetValue(IDbDataParameter parameter, SagaKey value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = value.Value;
    }
}

public class IdentityHandler : PeachtreeBusTypeHandler<Identity>
{
    public override Identity Parse(object value)
    {
        var l = (long)value;
        return l == 0 ? Identity.Undefined : new Identity(l);
    }

    public override void SetValue(IDbDataParameter parameter, Identity value)
    {
        parameter.DbType = DbType.Int64;
        parameter.Value = value.RequireValid().Value;
    }
}

public class UniqueIdentityHandler : PeachtreeBusTypeHandler<UniqueIdentity>
{
    public override UniqueIdentity Parse(object value)
    {
        var guid = (Guid)value;
        return guid == Guid.Empty ? UniqueIdentity.Empty : new(guid);
    }

    public override void SetValue(IDbDataParameter parameter, UniqueIdentity value)
    {
        parameter.DbType = DbType.Guid;
        parameter.Value = value.RequireValid().Value;
    }
}

public class SubscriberIdHandler : PeachtreeBusTypeHandler<SubscriberId>
{
    public override SubscriberId Parse(object value)
    {
        var subscriberId = (string)value;
        return string.IsNullOrEmpty(subscriberId) ? SubscriberId.Invalid : new(subscriberId);
    }

    public override void SetValue(IDbDataParameter parameter, SubscriberId value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = value.RequireValid().Value;
    }
}

public class TopicHandler : PeachtreeBusTypeHandler<Topic>
{
    [ExcludeFromCodeCoverage] // At the moment, we don't ever read categories from the DB so this is never used.
    public override Topic Parse(object value) => new((string)value);

    public override void SetValue(IDbDataParameter parameter, Topic value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = value.Value;
    }
}

public class HeadersHandler(
    ISerializer serializer)
    : PeachtreeBusTypeHandler<Headers>
{
    public override Headers Parse(object value)
    {
        var strValue = (string)value;
        if (string.IsNullOrEmpty(strValue))
            return new() { WasDeserialized = false };

        try
        {
            return serializer.Deserialize<Headers>(new(strValue));
        }
        catch (Exception ex)
        {
            return new()
            {
                WasDeserialized = false,
                DeserializationException = ex,
            };
        }
    }

    public override void SetValue(IDbDataParameter parameter, Headers? value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = serializer.Serialize(value).Value;
    }
}

public class SerializedHandler<T>(
    ISerializer serializer)
    : PeachtreeBusTypeHandler<T>
{
    public override T Parse(object value)
    {
        // because the SQL code doesn't know
        // what serializer is in use, it can't
        // provide a dummy string, but we need to not fail
        // when reading things like message data and saga data.
        var strValue = (string)value;
        return string.IsNullOrEmpty(strValue)
            ? default!
            : serializer.Deserialize<T>(new(strValue));
    }

    public override void SetValue(IDbDataParameter parameter, T? value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = serializer.Serialize(value).Value;
    }
}
