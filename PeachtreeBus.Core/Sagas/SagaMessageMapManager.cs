using PeachtreeBus.Exceptions;
using System;
using System.Collections.Concurrent;

namespace PeachtreeBus.Sagas
{
    public interface ISagaMessageMapManager
    {
        SagaKey GetKey(object saga, object message);
    }

    /// <summary>
    /// Maintains a set of SagaMessageMaps for the message processor to resolve 
    /// Saga Keys when a saga message is processed.
    /// </summary>
    public class SagaMessageMapManager : ISagaMessageMapManager
    {
        private readonly ConcurrentDictionary<Type, Lazy<SagaMessageMap>> _maps = [];

        /// <summary>
        /// Gets a Saga Key for a given Saga and Message.
        /// </summary>
        /// <param name="saga"></param>
        /// <param name="message"></param>
        /// <returns></returns>
        public SagaKey GetKey(object saga, object message)
        {
            var sagaType = saga.GetType();

            var map = _maps.GetOrAdd(
                sagaType,
                _ => new(() => CreateMap(sagaType, saga))).Value;

            // Get the saga key for the message using the map.
            return map.GetKey(message);
        }

        private static SagaMessageMap CreateMap(Type sagaType, object saga)
        {
            // A message for this saga hasn't been processed yet in this process, so we need to
            // create the map.

            var mapper = new SagaMessageMap();
            Type[] parameterTypes = [typeof(SagaMessageMap)];

            // A saga always has a ConfigureMessageKeys method as it is required by the abstract class.
            var configureMethod = sagaType.GetMethod("ConfigureMessageKeys", parameterTypes);
            configureMethod = UnreachableException.ThrowIfNull(configureMethod,
                message: "Saga<> must have a ConfigureMessageKeys method.");

            configureMethod.Invoke(saga, [mapper]);

            // Future Enhancement, check that ConfigureMessageKeys mapped all message types that the saga has interfaces for, 
            // and only those message types.

            return mapper;
        }
    }
}
