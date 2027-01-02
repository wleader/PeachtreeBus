using Microsoft.Extensions.Logging;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Serialization;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;
using PeachtreeBus.Exceptions;

namespace PeachtreeBus.Subscriptions
{
    /// <summary>
    /// Defines an interface for reading and updating subscription messages.
    /// </summary>
    public interface ISubscribedReader
    {
        /// <summary>
        /// Gets one message and deserializes it and its headers into a message context.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<Result<SubscribedContext>> GetNext(CancellationToken cancellationToken = default);
        Task Complete(SubscribedContext subscriptionContext);
        Task Fail(SubscribedContext subscriptionContext, Exception ex);
        Task FailImmediately(UnusableResult<SubscribedContext> result);
    }

    /// <summary>
    /// Reads and updates, completes, and fails subscribed messages.
    /// </summary>
    public class SubscribedReader(
        IBusDataAccess dataAccess,
        ISerializer serializer,
        ILogger<SubscribedReader> log,
        IMeters meters,
        ISystemClock clock,
        ISubscribedFailures failures,
        ISubscribedRetryStrategy retryStrategy,
        IClassNameService classNameService,
        ISubscriptionData subscriptionData)
        : ISubscribedReader
    {
        /// <summary>
        /// Completes a subscribed message
        /// </summary>
        /// <param name="subscriptionContext"></param>
        /// <returns></returns>
        public async Task Complete(SubscribedContext subscriptionContext)
        {
            subscriptionContext.Data.Completed = clock.UtcNow;
            meters.CompleteMessage();
            await dataAccess.CompleteMessage(subscriptionContext.Data);
        }

        /// <summary>
        /// Fails a subscribed message
        /// </summary>
        /// <param name="subscriptionContext"></param>
        /// <param name="exception"></param>
        /// <returns></returns>
        public async Task Fail(SubscribedContext subscriptionContext, Exception exception)
        {
            subscriptionContext.Data.Retries++;
            subscriptionContext.Headers.ExceptionDetails = exception.ToString();
            subscriptionContext.Data.Headers = subscriptionContext.Headers;

            var retryResult = retryStrategy.DetermineRetry(subscriptionContext, exception, subscriptionContext.Data.Retries);

            if (retryResult.ShouldRetry)
            {
                subscriptionContext.Data.NotBefore = clock.UtcNow.Add(retryResult.Delay);
                log.MessageWillBeRetried(subscriptionContext.Data.MessageId, subscriptionContext.SubscriberId, subscriptionContext.Data.NotBefore);
                meters.RetryMessage();
                await dataAccess.UpdateMessage(subscriptionContext.Data);
            }
            else
            {
                log.MessageFailed(subscriptionContext.Data.MessageId, subscriptionContext.SubscriberId);
                subscriptionContext.Data.Failed = clock.UtcNow;
                meters.FailMessage();
                await dataAccess.FailMessage(subscriptionContext.Data);
                await failures.Failed(subscriptionContext, subscriptionContext.Message, exception);
            }
        }
        
        public async Task FailImmediately(UnusableResult<SubscribedContext> result)
        {
            var data = result.Value.Data;
            log.MessageFailed(data.MessageId, data.SubscriberId);
            
            // create headers that can be serialized if needed.
            var headers = data.Headers.IsSuccess ? data.Headers.Value : new();
            // update the exception details,
            var exception = new UnprocessableSubscribedMessageException(
                data.MessageId,
                data.SubscriberId,
                result.Failure.Message,
                result.Failure.GetException());
            headers.ExceptionDetails = exception.ToString();
            // update the data row.
            data.Headers = headers;
            data.Failed = clock.UtcNow;
            meters.FailMessage();
            await dataAccess.FailMessage(data);
            await failures.Failed(result.Value, result.Value.Message, exception);
        }

        /// <summary>
        /// Reads an eligible subscribed message.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<Result<SubscribedContext>> GetNext(CancellationToken cancellationToken = default)
        {
            // get a message.
            // if it returned null there is no message to process currently.
            var message
                = await dataAccess.GetPendingSubscribed(subscriptionData.CurrentSubscriberIds);
            if (message == null) return new NoResult<SubscribedContext>();

            var context = new SubscribedContext()
            {
                Data = message,
                Message = null!,
                CancellationToken = cancellationToken,
            };

            if (message.Headers.IsFailure)
            {
                if (message.Headers.Failure is ExceptionFailure efr)
                {
                    log.HeaderDeserializeException(message.MessageId, message.SubscriberId, efr.Exception);
                }
                else
                {
                    log.HeaderNotDeserializable(message.MessageId, message.SubscriberId);
                }
                
                return new UnusableResult<SubscribedContext>(
                    new MessageFailure("Invalid Headers", message.Headers.Failure),
                    context);
            }

            // Deserialize the message.
            var messageType = classNameService.GetTypeForClassName(context.MessageClass);
            if (messageType is null)
            {
                log.MessageClassNotRecognized(
                    context.MessageClass,
                    context.MessageId,
                    context.SubscriberId);
                return new UnusableResult<SubscribedContext>("Message Class Not Recognized", context);
            }

            try
            {
                context.Message = serializer.Deserialize(message.Body, messageType);
            }
            catch (Exception ex)
            {
                log.BodyNotDeserializable(message.MessageId, context.SubscriberId, ex);
                return new UnusableResult<SubscribedContext>(ex, context);
            }

            return context;
        }
    }
}
