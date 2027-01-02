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

/// <summary>
/// Supports reading and writing Convertibles
/// </summary>
public class ConvertableHandler<T>(
    ISerializer serializer)
    : PeachtreeBusTypeHandler<Convertable<T>>
{
    /// <summary>
    /// Reads serializable objects from the database.
    /// Wraps successful reads in Serializable.
    /// Failures are returned as DeserializationFailed.
    /// Allows DB read to continue even when a field contains data
    /// that can't be deserialized.
    /// </summary>
    public override Convertable<T> Parse(object value)
    {
        var strValue = (string)value;
        if (string.IsNullOrEmpty(strValue))
            return "Value cannot be null or empty";

        try
        {
            return serializer.Deserialize<T>(new(strValue));
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>
    /// Converts a Convertable to a serialized string.
    /// Will throw if the Convertable is not a 'Success'.
    /// Prevents bad data from being written back to the database.
    /// </summary>
    public override void SetValue(IDbDataParameter parameter, Convertable<T>? value)
    {
        // this method is called when writing a value to the DB.
        // Do not allow a null or failure to be written.
        if (value?.IsFailure ?? true) 
            throw new ArgumentException("Value cannot be null or a failure.", nameof(value));

        parameter.DbType = DbType.String;
        parameter.Value = serializer.Serialize(value.Value).Value;
    }
}

/// <summary>
/// Supports writing a Serializable to the DB.
/// Refuses to read a Serializable from the DB.
/// Reading code must target Convertable.
/// </summary>
public class SerializableHandler<T>(
    ISerializer serializer)
    : PeachtreeBusTypeHandler<Serializable<T>>
{
    /// <summary>
    /// Always throws.
    /// Reading code should read into Convertable.
    /// </summary>
    public override Serializable<T> Parse(object value)
    {
        throw new InvalidOperationException(
            "When reading from the database, the target type must be Convertable<T>, not Serializable<T>.");
    }

    /// <summary>
    /// Supports writing Serializable to the DB.
    /// </summary>
    public override void SetValue(IDbDataParameter parameter, Serializable<T>? value)
    {
        ArgumentNullException.ThrowIfNull(value);
        parameter.DbType = DbType.String;
        parameter.Value = serializer.Serialize(value.Value).Value;
    }
}
