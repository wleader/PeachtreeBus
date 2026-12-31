using System;
using PeachtreeBus.Example.Subscriptions;

namespace PeachtreeBus.Example;

public static class CreateBusConfiguration
{
    public static IBusConfiguration Create(string connectionString)
    {
        return new BusConfiguration()
        {
            // required. This must always be configured.
            Schema = new("PeachtreeBus"),
            // required. What SQL Server database to use.
            ConnectionString = connectionString,

            // if configured this process should receive and process messages from this queue.
            QueueConfiguration = new()
            {
                QueueName = new("SampleQueue"),

                // Determines if the default IHandleFailedQueueMessages will be registered.
                // The default handler does nothing.
                // If false, you must register your own implementation of IHandleFailedQueueMessages with the container.
                UseDefaultFailedHandler = true,

                // Determines if the default IQueueRetryStrategy will be registered.
                // The Default strategy retries up to 5 times, waiting 5 seconds longer after each failure.
                // if false you must register your own implementation of IQueueRetryStrategy
                UseDefaultRetryStrategy = true,

                // determines which messages to automatically cleaned up.
                CleanFailed = true,
                CleanCompleted = true,
                // determines how old message have to be in order to be cleaned.
                CleanFailedAge = TimeSpan.FromDays(7),
                CleanCompleteAge = TimeSpan.FromDays(1),
                // how often to perform the cleanup.
                CleanInterval = TimeSpan.FromMinutes(5),

            },

            // If configured this causes the process to search for and process subscribed messages.
            SubscriptionConfiguration = new()
            {
                // In a real application:
                // If you want each instance of a process to get the messages, you would use a different subscriber ID for each.
                // If you only want one instance and don't care which one, you would use the same subscriber ID in each instance. 
                // You could mix and match and have some topics go to all instances and other topics only go to one instance. 
                Subscriptions = 
                [
                    new(new ("PeachtreeBus.Example"), Topics.Announcements)
                ],

                // When adding or updating the subscriptions table, this determines how long the subscription
                // is considered valid for. If the subscription is updated, it will be removed after this amount of time.
                Lifespan = TimeSpan.FromDays(1),

                // Determines if the default IHandleFailedSubscribedMessages will be registered.
                // The default handler does nothing.
                // If false, you must register your own implementation of IHandleFailedSubscribedMessages with the container.
                UseDefaultFailedHandler = true,

                // Determines if the default ISubscribedRetryStrategy will be registered.
                // The Default strategy retries up to 5 times, waiting 5 seconds longer after each failure.
                // if false you must register your own implementation of ISubscribedRetryStrategy
                UseDefaultRetryStrategy = true,

                // determines which messages to automatically cleaned up.
                CleanFailed = true,
                CleanCompleted = true,
                // determines how old message have to be in order to be cleaned.
                CleanFailedAge = TimeSpan.FromDays(7),
                CleanCompleteAge = TimeSpan.FromDays(1),
                // how often to perform the cleanup.
                CleanInterval = TimeSpan.FromMinutes(5),
            },

            PublishConfiguration = new()
            {
                // When publishing a message to subscribers, this determines how long the message
                // can stay in the pending messages before it is considered abandoned.
                Lifespan = TimeSpan.FromDays(1),
            },
        };
    }
}
