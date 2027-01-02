using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PeachtreeBus.Queues;

/// <summary>
///  Adds a message to a queue using an IBusDataAccess.
/// </summary>
public class QueueWriter(
    ISystemClock clock,
    ISendPipelineInvoker pipelineInvoker,
    IClassNameService classNameService)
    : IQueueWriter
{
    public async Task WriteMessage(
        QueueName queueName,
        IQueueMessage message,
        DateTime? notBefore = null,
        int priority = 0,
        UserHeaders? userHeaders = null,
        bool newConveration = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var context = new SendContext()
        {
            Data = new()
            {
                NotBefore = notBefore ?? clock.UtcNow,
                Headers = new Headers
                {
                    MessageClass = classNameService.GetClassNameForType(message.GetType()),
                    UserHeaders = userHeaders ?? []
                },
                MessageId = UniqueIdentity.New(),
                Body = default!,
                Enqueued = clock.UtcNow,
                Priority = priority,
            },
            Destination = queueName,
            Message = message,
            StartNewConversation = newConveration,
            CancellationToken = cancellationToken,
        };

        await pipelineInvoker.Invoke(context);
    }
}

