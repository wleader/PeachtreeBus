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
    public Identity Id { get; set; }

    /// <summary>
    /// A Unique ID. Maybe redundant, but good for logging.
    /// </summary>
    public required UniqueIdentity MessageId { get; set; }

    /// <summary>
    /// Used to prioritize which messages are processed first.
    /// Higher numbers are processed before lower numbers.
    /// </summary>
    public required int Priority { get; set; }

    /// <summary>
    /// Set to a time in the future to delay processing of the message.
    /// </summary>
    public required UtcDateTime NotBefore { get; set; }

    /// <summary>
    /// When the message was enqueued.
    /// </summary>
    public required UtcDateTime Enqueued { get; set; }

    /// <summary>
    /// When the message was successfully processed.
    /// </summary>
    public UtcDateTime? Completed { get; set; }

    /// <summary>
    /// When the message exceeded its retry limit.
    /// </summary>
    public UtcDateTime? Failed { get; set; }

    /// <summary>
    /// How many times previously has the message been attempted and failed.
    /// </summary>
    public byte Retries { get; set; }

    /// <summary>
    /// Serialized Message Headers
    /// </summary>
    public required Convertable<Headers> Headers { get; set; }

    /// <summary>
    /// Serialized Message Body
    /// </summary>
    public required SerializedData Body { get; set; }
}
