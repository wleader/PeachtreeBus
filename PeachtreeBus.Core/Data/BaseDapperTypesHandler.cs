using System.Threading;
using PeachtreeBus.Sagas;
using PeachtreeBus.Serialization;

namespace PeachtreeBus.Data;

public interface IDapperTypesHandler
{
    bool Configure();
}

/// <summary>
/// Configures Dapper to be able to convert PeachtreeBus types to DB specific types.
/// </summary>
public abstract class BaseDapperTypesHandler(
    ISqlMapper sqlMapper,
    ISerializer serializer)
    : IDapperTypesHandler
{
    private bool _typeHandlersAdded;
    private readonly Lock _lock = new();
    protected ISqlMapper SqlMapper { get; } = sqlMapper;

    public bool Configure()
    {
        lock (_lock)
        {
            if (_typeHandlersAdded)
                return true;

            SqlMapper.AddTypeHandler(new SerializedDataHandler());
            SqlMapper.AddTypeHandler(new SagaKeyHandler());
            SqlMapper.AddTypeHandler(new IdentityHandler());
            SqlMapper.AddTypeHandler(new UniqueIdentityHandler());
            SqlMapper.AddTypeHandler(new SubscriberIdHandler());
            SqlMapper.AddTypeHandler(new TopicHandler());
            
            // There are two for each.
            // ConvertableHandler is used for reading from the DB can can return
            // Serializable<T> or DeserializationFailed<T>.
            // ConvertableHandler refuses to write to the DB.
            // SerializableHandler is used for writing to the DB and will only
            // accept a Serializable<T>.
            // SerializableHandler refuses to read from the DB.
            SqlMapper.AddTypeHandler(new ConvertableHandler<Headers>(serializer));
            SqlMapper.AddTypeHandler(new SerializableHandler<Headers>(serializer));
            SqlMapper.AddTypeHandler(new ConvertableHandler<SagaMetaData>(serializer));
            SqlMapper.AddTypeHandler(new SerializableHandler<SagaMetaData>(serializer));

            AddDbSpecificTypeHandlers();
            
            Dapper.SqlMapper.PurgeQueryCache();
            _typeHandlersAdded = true;
        }
        return true;
    }

    protected abstract void AddDbSpecificTypeHandlers();
}