using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PeachtreeBus.Data;
using PeachtreeBus.Sagas;
using PeachtreeBus.Serialization;
using PeachtreeBus.Subscriptions;
using SqlMapper = Dapper.SqlMapper;

namespace PeachtreeBus.Core.Tests.Data;

[TestClass]
public abstract class DapperTypeMappersFixture<TTypesHandler> where TTypesHandler : IDapperTypesHandler
{
    [ExcludeFromCodeCoverage(Justification = "Generated Code")]
    private readonly record struct AddedHandler(Type TypeHandled, object Handler);
    
    protected Mock<ISerializer> Serializer { get; } = new();
    protected Mock<ISqlMapper> SqlMapper { get; } = new();
    protected TTypesHandler _handler = default!;
    private readonly List<AddedHandler> _addedHandlers = [];
    
    public virtual void Initialize()
    {
        _addedHandlers.Clear();
        SqlMapper.Reset();
        SqlMapper.Setup(x => x.AddTypeHandler(It.IsAny<SqlMapper.TypeHandler<It.IsAnyType>>()))
            .Callback(new InvocationAction(invocation =>
            {
                _addedHandlers.Add(new(
                    invocation.Method.GetGenericArguments()[0],
                    invocation.Arguments[0]));
            }));
        Serializer.Reset();
        _handler = CreateHandler();
    }

    protected abstract TTypesHandler CreateHandler();

    protected void Then_TypeHandlerRegistered<TType, THandler>()
    {
        var count = _addedHandlers.Count(x => x.TypeHandled == typeof(TType));
        Assert.AreNotEqual(0, count, "No handler registered for type " + typeof(TType));
        Assert.IsTrue(count < 2, "Multiple handlers registered for type " + typeof(TType));
        var handler =  _addedHandlers.Single(x => x.TypeHandled == typeof(TType)).Handler;
        Assert.IsInstanceOfType<THandler>(handler, "The handler for type " + typeof(TType) + " does not match the expected type " + typeof(THandler));
    }
    
    [TestMethod]
    public void When_Configure_Then_CommonTypeHandlersRegistered()
    {
        _handler.Configure();
        Then_TypeHandlerRegistered<SerializedData, SerializedDataHandler>();
        Then_TypeHandlerRegistered<SagaKey, SagaKeyHandler>();
        Then_TypeHandlerRegistered<Identity, IdentityHandler>();
        Then_TypeHandlerRegistered<UniqueIdentity, UniqueIdentityHandler>();
        Then_TypeHandlerRegistered<SubscriberId, SubscriberIdHandler>();
        Then_TypeHandlerRegistered<Topic, TopicHandler>();
        Then_TypeHandlerRegistered<Convertable<Headers>, ConvertableHandler<Headers>>();
        Then_TypeHandlerRegistered<Convertable<SagaMetaData>, ConvertableHandler<SagaMetaData>>();
        Then_TypeHandlerRegistered<Serializable<Headers>, SerializableHandler<Headers>>();
        Then_TypeHandlerRegistered<Serializable<SagaMetaData>, SerializableHandler<SagaMetaData>>();
    }

    [TestMethod]
    public void When_ConfigureTwice_Then_NoError()
    {
        _handler.Configure();
        _handler.Configure();
    }
}
