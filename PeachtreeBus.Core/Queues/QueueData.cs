using PeachtreeBus.Data;

namespace PeachtreeBus.Queues;

/// <summary>
/// Represents a row in a queue table.
/// </summary>
public class QueueData
{
    /// <summary>
    /// Primary Key Identity
    /// </summary>
    public virtual Identity Id { get; set; }

    /// <summary>
    /// A Unique ID. Maybe redundant, but good for logging.
    /// </summary>
    public virtual required UniqueIdentity MessageId { get; set; }

    /// <summary>
    /// Used to prioritize which messages are processed first.
    /// Higher numbers are processed before lower numbers.
    /// </summary>
    public virtual required int Priority { get; set; }

    /// <summary>
    /// Set to a time in the future to delay processing of the message.
    /// </summary>
    public virtual required UtcDateTime NotBefore { get; set; }

    /// <summary>
    /// When the message was enqueued.
    /// </summary>
    public virtual required UtcDateTime Enqueued { get; set; }

    /// <summary>
    /// When the message was successfully processed.
    /// </summary>
    public virtual UtcDateTime? Completed { get; set; }

    /// <summary>
    /// When the message exceeded its retry limit.
    /// </summary>
    public virtual UtcDateTime? Failed { get; set; }

    /// <summary>
    /// How many times previously has the message been attempted and failed.
    /// </summary>
    public virtual byte Retries { get; set; }

    /// <summary>
    /// Serialized Message Headers
    /// </summary>
    public virtual required Headers Headers { get; set; }

    /// <summary>
    /// Serialized Message Body
    /// </summary>
    public virtual required SerializedData Body { get; set; }
}
