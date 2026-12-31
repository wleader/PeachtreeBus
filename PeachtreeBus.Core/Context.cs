using PeachtreeBus.ClassNames;
using PeachtreeBus.Data;
using PeachtreeBus.Queues;
using System;
using System.Threading;

namespace PeachtreeBus;

/// <inheritdoc/>
public abstract class Context : IContext
{
    /// <inheritdoc/>
    public required object Message { get; set; } = null!;

    /// <inheritdoc/>
    public IServiceProvider? ServiceProvider { get; set; }

    /// <inheritdoc/>
    public abstract ClassName MessageClass { get; }

    public required CancellationToken CancellationToken { get; init; }
}

/// <summary>
/// Context information for incoming messages
/// </summary>
public abstract class IncomingContext<TQueueData>
    : Context
    , IIncomingContext
    where TQueueData : QueueData
{
    /// <summary>
    /// The Model of the message as was stored the database.
    /// </summary>
    public required TQueueData Data { get; init; }

    /// <summary>
    /// The internal headers used by the messaging library.
    /// </summary>
    public Headers Headers => Data.Headers;

    /// <summary>
    /// The priority value of the message being handled.
    /// </summary>
    public int MessagePriority => Data.Priority;

    /// <summary>
    /// The time the message was sent.
    /// </summary>
    public UtcDateTime EnqueuedTime => Data.Enqueued;

    /// <inheritdoc/>
    public UtcDateTime NotBefore => Data.NotBefore;

    /// <summary>
    /// A Unique ID for the message.
    /// </summary>
    public UniqueIdentity MessageId => Data.MessageId;

    /// <inheritdoc/>
    public override ClassName MessageClass => Headers.MessageClass;

    /// <inheritdoc/>
    public IReadOnlyUserHeaders UserHeaders => Headers.UserHeaders;

    /// <inheritdoc/>
    public bool Unprocessable { get; internal set; }
}

/// <inheritdoc/>
public abstract class OutgoingContext<TQueueData>
    : Context
    , IOutgoingContext
    where TQueueData : QueueData
{
    /// <summary>
    /// The internal data for the message.
    /// </summary>
    public required TQueueData Data { get; init; }

    /// <inheritdoc/>
    public UtcDateTime NotBefore { get => Data.NotBefore; set => Data.NotBefore = value; }

    /// <inheritdoc/>
    public int MessagePriority { get => Data.Priority; set => Data.Priority = value; }

    /// <inheritdoc/>
    public bool StartNewConversation { get; set; }

    /// <inheritdoc/>
    public UserHeaders UserHeaders => Data.Headers.UserHeaders;

    /// <inheritdoc/>
    public override ClassName MessageClass => Data.Headers.MessageClass;
}




