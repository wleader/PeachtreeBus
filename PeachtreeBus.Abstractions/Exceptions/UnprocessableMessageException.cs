using System;
using PeachtreeBus.Data;
using PeachtreeBus.Queues;
using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Exceptions;

public abstract class UnprocessableMessageException(
    string message,
    UniqueIdentity messageId,
    string additionalInformation,
    Exception? innerException = null) 
    : PeachtreeBusException(message, innerException)
{
    public UniqueIdentity MessageId => messageId;
    public string AdditionalInformation => additionalInformation;
}

public class UnprocessableQueueMessageException(
    UniqueIdentity messageId,
    QueueName queueName,
    string additionalInformation,
    Exception? innerException)
    : UnprocessableMessageException(
        "An unprocessable queue message was encountered.",
        messageId,
        additionalInformation,
        innerException)
{
    public QueueName QueueName => queueName;
}

public class UnprocessableSubscribedMessageException(
    UniqueIdentity messageId,
    SubscriberId subscriberId,
    string additionalInformation, 
    Exception? innerException)
    : UnprocessableMessageException(
        "An unprocessable Subscribed Message was encountered.",
        messageId,
        additionalInformation, 
        innerException)
{
    public SubscriberId SubscriberId => subscriberId;
}