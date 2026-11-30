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
            SqlMapper.AddTypeHandler(new SerializedHandler<Headers>(serializer));
            SqlMapper.AddTypeHandler(new SerializedHandler<SagaMetaData>(serializer));
            
            AddDbSpecificTypeHandlers();
            
            Dapper.SqlMapper.PurgeQueryCache();
            _typeHandlersAdded = true;
        }
        return true;
    }

    protected virtual void AddDbSpecificTypeHandlers() { }
}