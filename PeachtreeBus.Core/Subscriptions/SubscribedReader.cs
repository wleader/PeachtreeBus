using Microsoft.Extensions.Logging;
using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Serialization;
using PeachtreeBus.Telemetry;
using System;
using System.Threading;
using System.Threading.Tasks;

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
        Task<SubscribedContext?> GetNext(CancellationToken cancellationToken = default);
        Task Complete(SubscribedContext subscriptionContext);
        Task Fail(SubscribedContext subscriptionContext, Exception ex);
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

        /// <summary>
        /// Reads an eligible subscribed message.
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<SubscribedContext?> GetNext(CancellationToken cancellationToken = default)
        {
            // get a message.
            // if it returned null there is no message to process currently.
            var subscriptionMessage = await dataAccess.GetPendingSubscribed(subscriptionData.CurrentSubscriberIds);
            if (subscriptionMessage == null) return null;

            var context = new SubscribedContext()
            {
                Data = subscriptionMessage,
                Message = null!,
                CancellationToken = cancellationToken,
            };

            if (context.Headers is null)
            {
                log.HeaderNotDeserializable(subscriptionMessage.MessageId, context.SubscriberId);
                // this might not work, The body might deserialize but there won't be an
                // IHandleMessages<System.Object> so it won't get handled. This really just gives
                // us a chance to get farther and log more about the bad message.
                // this message would probably have to be removed from the database by hand?
                context.Data.Headers = new() { MessageClass = ClassName.Default };
            }

            // Deserialize the message.
            var messageType = classNameService.GetTypeForClassName(context.MessageClass);
            if (messageType is null)
            {
                log.MessageClassNotRecognized(
                    context.MessageClass,
                    context.MessageId,
                    context.SubscriberId);

                return context;
            }

            try
            {
                context.Message = serializer.Deserialize(subscriptionMessage.Body, messageType);
            }
            catch (Exception ex)
            {
                log.BodyNotDeserializable(subscriptionMessage.MessageId, context.SubscriberId, ex);
            }

            return context;
        }
    }
}
