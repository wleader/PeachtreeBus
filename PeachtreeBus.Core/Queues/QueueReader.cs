using Microsoft.Extensions.Logging;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Exceptions;
using PeachtreeBus.Sagas;
using PeachtreeBus.Serialization;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Queues
{
    /// <summary>
    /// Defines an interface for reading and completing messages,
    /// and loading and saving saga data.
    /// </summary>
    public interface IQueueReader
    {
        /// <summary>
        /// Gets one message and deserializes it and its headers into a message context.
        /// </summary>
        /// <param name="queueName"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<QueueContext?> GetNext(QueueName queueName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks a message as successfully processed.
        /// </summary>
        /// <param name="context"></param>
        Task Complete(QueueContext context);

        /// <summary>
        /// Sets a message to be processed later.
        /// </summary>
        /// <param name="context"></param>
        /// <param name="milliseconds"></param>
        Task DelayMessage(QueueContext context, int milliseconds);

        /// <summary>
        /// Increases the retry count on the message.
        /// Records the exception details.
        /// Marks the message failed if it exceeded the retry count.
        /// </summary>
        /// <param name="context"></param>
        /// <param name="exception"></param>
        Task Fail(QueueContext context, Exception exception);

        /// <summary>
        /// Reads and deserialized saga data into the Message Context.
        /// and the saga itself.
        /// </summary>
        /// <param name="saga">The saga to load data for.</param>
        /// <param name="context">The message context. SagaKey must be set.</param>
        Task LoadSaga(object saga, QueueContext context);

        /// <summary>
        /// Stores the saga data in the database after a message is processed.
        /// If the saga is complete, the data is deleted from the database.
        /// </summary>
        /// <param name="saga"></param>
        /// <param name="context"></param>
        Task SaveSaga(object saga, QueueContext context);
    }

    /// <summary>
    /// Implements IQueueReader Using an IBusDataAccess and JSON serialization.
    /// </summary>
    /// <remarks>
    /// Constructor.
    /// </remarks>
    /// <param name="dataAccess">The Data access.</param>
    /// <param name="log"></param>
    public class QueueReader(IBusDataAccess dataAccess,
        ILogger<QueueReader> log,
        IMeters meters,
        ISerializer serializer,
        ISystemClock clock,
        IQueueFailures failures,
        IQueueRetryStrategy retryStrategy,
        IClassNameService classNameService) : IQueueReader
    {
        /// <inheritdoc/>
        public async Task<QueueContext?> GetNext(QueueName queueName, CancellationToken cancellationToken = default)
        {
            // get a message.
            // if it returned null there is no message to process currently.
            var queueMessage = await dataAccess.GetPendingQueued(queueName);
            if (queueMessage == null) return null;

            var result = new QueueContext()
            {
                Data = queueMessage,
                SourceQueue = queueName,
                Message = null!,
                CancellationToken = cancellationToken
            };

            if (result.Headers is null)
            {
                log.HeaderNotDeserializable(queueMessage.MessageId, queueName);
                // this might not work, The body might deserialize but there won't be an
                // IHandleMessages<System.Object> so it won't get handled. This really just gives
                // us a chance to get farther and log more about the bad message.
                // this message would probably have to be removed from the database by hand?
                result.Data.Headers = new() { MessageClass = ClassName.Default };
            }

            // Deserialize the message.
            var messageType = classNameService.GetTypeForClassName(result.MessageClass);
            if (messageType is null)
            {
                log.MessageClassNotRecognized(result.MessageClass, queueMessage.MessageId, queueName);
                return result;
            }

            try
            {
                result.Message = serializer.Deserialize(queueMessage.Body, messageType);
            }
            catch (Exception ex)
            {
                log.BodyNotDeserializable(queueMessage.MessageId, queueName, ex);
            }

            return result;
        }

        /// <inheritdoc/>
        public async Task Complete(QueueContext messageContext)
        {
            messageContext.Data.Completed = clock.UtcNow;
            meters.CompleteMessage();
            await dataAccess.CompleteMessage(messageContext.Data, messageContext.SourceQueue);
        }

        /// <inheritdoc/>
        public async Task Fail(QueueContext context, Exception exception)
        {
            context.Data.Retries++;
            context.Headers.ExceptionDetails = exception.ToString();
            context.Data.Headers = context.Headers;

            var retryResult = retryStrategy.DetermineRetry(context, exception, context.Data.Retries);

            if (retryResult.ShouldRetry)
            {
                context.Data.NotBefore = clock.UtcNow.Add(retryResult.Delay);
                log.MessageWillBeRetried(context.Data.MessageId, context.SourceQueue, context.Data.NotBefore);
                meters.RetryMessage();
                await dataAccess.UpdateMessage(context.Data, context.SourceQueue);
            }
            else
            {
                log.MessageFailed(context.Data.MessageId, context.SourceQueue);
                context.Data.Failed = clock.UtcNow;
                meters.FailMessage();
                await dataAccess.FailMessage(context.Data, context.SourceQueue);
                await failures.Failed(context, context.Message, exception);
            }
        }

        /// <inheritdoc/>
        public async Task LoadSaga(object saga, QueueContext context)
        {
            // work out the class name of the saga.
            var sagaType = saga.GetType();
            var nameProperty = sagaType.GetProperty("SagaName", typeof(SagaName));
            nameProperty = UnreachableException.ThrowIfNull(nameProperty,
                message: "Saga<> must have a SagaName property of type SagaName.");

            var sagaNameObject = nameProperty.GetValue(saga);
            sagaNameObject = UnreachableException.ThrowIfNull(sagaNameObject,
                message: "The SagaName Type must not be a nullable type.");

            var sagaName = (SagaName)sagaNameObject;
            IncorrectImplementationException.ThrowIfNull(sagaName.Value,
                sagaType,
                typeof(Saga<>),
                message: "Saga<>.SagaName must not return an uninitialized SagaName.");

            // fetch the data from the DB.
            log.LoadingSagaData(sagaName, context.SagaKey);
            context.SagaData = await dataAccess.GetSagaData(sagaName, context.SagaKey);

            if (context.SagaBlocked) return;

            // Hypothetically locked could be false, and SagaData could be null if the saga hasn't been started.
            // and if two saga starts are processed at the same time, a second insert will occur and 
            // that will fail with a duplicate key constraint.

            // determine the type to deserialize to or create.
            var dataProperty = sagaType.GetProperty("Data");
            dataProperty = UnreachableException.ThrowIfNull(dataProperty,
                message: "Saga<> must have a Data Property.");

            var sagaDataType = dataProperty.PropertyType;

            object? dataObject;
            if (context.SagaData == null)
            {
                // no data in the DB, create a new object.
                dataObject = Activator.CreateInstance(sagaDataType);
                dataObject = UnreachableException.ThrowIfNull(dataObject,
                    message: "Saga<TSagaData> type parameter must be a reference type (where TSagaData : class, new()).");
            }
            else
            {
                // deserialize
                // try catch needed? Probably better to throw and let the error handling deal with it.
                // Someone may have to fix the saga data and retry the failed message though.
                dataObject = serializer.Deserialize(context.SagaData.Data, sagaDataType);
            }

            // assign the data to the saga.
            dataProperty.SetValue(saga, dataObject);
        }


        /// <inheritdoc/>
        public async Task SaveSaga(object saga, QueueContext context)
        {
            var sagaType = saga.GetType();
            var nameProperty = sagaType.GetProperty("SagaName", typeof(SagaName));
            nameProperty = UnreachableException.ThrowIfNull(nameProperty,
                message: "Saga<> must have a SagaName property of type SagaName.");

            var sagaNameObject = nameProperty.GetValue(saga);
            sagaNameObject = UnreachableException.ThrowIfNull(sagaNameObject,
                message: "The SagaName type must not be a nullable type.");

            var sagaName = (SagaName)sagaNameObject;
            IncorrectImplementationException.ThrowIfNull(sagaName.Value,
                sagaType,
                typeof(Saga<>),
                message: "Saga<>.SagaName must not return an uninitialized SagaName.");

            // if the saga is complete, we can delete the data.
            var completeProperty = sagaType.GetProperty("SagaComplete", typeof(bool));
            completeProperty = UnreachableException.ThrowIfNull(completeProperty,
                message: "Saga<> must have a SagaComplete property that is of type bool.");

            var isComplete = completeProperty.GetValue(saga) is true;
            if (isComplete)
            {
                log.DeletingSagaData(sagaName, context.SagaKey);
                await dataAccess.DeleteSagaData(sagaName, context.SagaKey);
                return;
            }

            log.SavingSagaData(sagaName, context.SagaKey);

            // the saga is not complete, serialize it.
            var dataProperty = sagaType.GetProperty("Data");
            dataProperty = UnreachableException.ThrowIfNull(dataProperty,
                message: "Saga<> implementations must have a Data property.");

            var dataObject = dataProperty.GetValue(saga);
            dataObject ??= Activator.CreateInstance(dataProperty.PropertyType);
            dataObject = UnreachableException.ThrowIfNull(dataObject,
                message: "Saga<TSagaData> type parameter must be a reference type (where TSagaData : class, new()).");

            var serializedData = serializer.Serialize(dataObject, dataProperty.PropertyType);

            if (context.SagaData == null)
            {
                // we have never persisted saga data for this instance (Message was a saga start message).
                // create a new row in the DB.
                context.SagaData = new SagaData
                {
                    SagaId = UniqueIdentity.New(),
                    Key = context.SagaKey,
                    Data = serializedData,
                    MetaData = new(clock.UtcNow, clock.UtcNow),
                    Blocked = false,
                };

                // if two start messages are processed at the same time, two inserts could occur on different threads.
                // if that happens, the second insert is expected to throw a duplicate key constraint violation.
                await dataAccess.InsertSagaData(context.SagaData, sagaName);
            }
            else
            {
                // update the existing row.
                context.SagaData.Data = serializedData;
                context.SagaData.MetaData = context.SagaData.MetaData with { LastMessageTime = clock.UtcNow };
                await dataAccess.UpdateSagaData(context.SagaData, sagaName);
            }
        }

        /// <inheritdoc/>
        public async Task DelayMessage(QueueContext messageContext, int milliseconds)
        {
            messageContext.Data.NotBefore = clock.UtcNow.AddMilliseconds(milliseconds);
            await dataAccess.UpdateMessage(messageContext.Data, messageContext.SourceQueue);
        }
    }
}
